#!/usr/bin/env python3
# -*- coding: utf-8 -*-
"""Publish a verified map set submitted through a GitHub issue.

The map editor opens a pre-filled issue (template: map-submission.md) after the
author has cleared the whole set locally. This script validates the JSON,
writes docs/maps/issue-<number>.json, refreshes docs/maps/index.json, pushes the
commit, then comments on and closes the issue.

Local test / manual mode:
  python3 tools/publish-cloud-map.py --local issue.json
where issue.json is {"number": 123, "author": "name", "title": "...", "body": "..."}
"""
import datetime
import json
import os
import re
import subprocess
import sys
import urllib.error
import urllib.request

ROOT = os.path.dirname(os.path.dirname(os.path.abspath(__file__)))
MAPS_DIR = os.path.join(ROOT, 'docs', 'maps')
INDEX_PATH = os.path.join(MAPS_DIR, 'index.json')
PAGES = 'https://neco-dot.github.io/pixel-runner'
MAX_MAPS = 20
MAX_TOTAL_CHARS = 60000
ALLOWED = set('#=^oF.TLECB')


class PublishError(Exception):
    pass


def set_hash(maps):
    text = '\n\n'.join(m.get('map', '') for m in maps)
    h1 = 0x811c9dc5
    h2 = 0x9e3779b9
    for ch in text:
        c = ord(ch)
        h1 = ((h1 ^ c) * 0x01000193) & 0xffffffff
        h2 = ((h2 ^ c) * 0x85ebca6b) & 0xffffffff
    return '%08x%08x' % (h1, h2)


def clean_name(value, fallback, limit=40):
    s = ''.join(' ' if ch in '\r\n\t' else ch for ch in str(value or '') if ch in '\r\n\t' or not ord(ch) < 32)
    s = s.strip()[:limit]
    return s or fallback


def normalize_map(text):
    if not isinstance(text, str) or not text.strip():
        raise PublishError('地图内容为空')
    lines = [line.strip() for line in text.replace('\r', '').split('\n') if line.strip()]
    if len(lines) != 11:
        raise PublishError('地图必须恰好 11 行（当前 %d 行）' % len(lines))
    width = max(len(line) for line in lines)
    if width < 20 or width > 240:
        raise PublishError('地图宽度需在 20～240 列之间（当前 %d）' % width)
    has_ground = False
    has_goal = False
    out = []
    for r, line in enumerate(lines):
        padded = line.ljust(width, '.')
        for c, ch in enumerate(padded):
            if ch not in ALLOWED:
                raise PublishError('第 %d 行第 %d 列有不支持的字符 %r' % (r + 1, c + 1, ch))
            if ch == '#':
                has_ground = True
            if ch == 'F':
                has_goal = True
        out.append(padded)
    if not has_ground:
        raise PublishError('至少需要一段地面 #')
    if not has_goal:
        raise PublishError('至少需要一个终点木门 F')
    return '\n'.join(out)


def validate_payload(payload):
    if not isinstance(payload, dict):
        raise PublishError('JSON 顶层必须是对象')
    maps = payload.get('maps')
    if not isinstance(maps, list) or not maps:
        raise PublishError('maps 必须是非空数组')
    if len(maps) > MAX_MAPS:
        raise PublishError('云端发布最多支持 %d 张地图' % MAX_MAPS)
    if payload.get('verified') is not True:
        raise PublishError('缺少通关验证（请使用编辑器「通关验证」后再发布）')
    given_hash = str(payload.get('hash') or '').lower()
    if not re.fullmatch(r'[0-9a-f]{16}', given_hash):
        raise PublishError('缺少有效的通关验证 hash')
    normalized = []
    for i, m in enumerate(maps):
        if not isinstance(m, dict):
            raise PublishError('第 %d 张地图格式错误' % (i + 1))
        normalized.append({
            'name': clean_name(m.get('name'), '地图 %d' % (i + 1)),
            'map': normalize_map(m.get('map')),
        })
    if set_hash(normalized) != given_hash:
        raise PublishError('通关验证 hash 与地图内容不一致（地图在通关后被修改过，请重新验证）')
    if sum(len(m['map']) for m in normalized) > MAX_TOTAL_CHARS:
        raise PublishError('地图集总内容过大（云端发布上限约 %d 字符）' % MAX_TOTAL_CHARS)
    return {
        'v': 1,
        'name': clean_name(payload.get('name'), '未命名地图集'),
        'maps': normalized,
        'verified': True,
        'hash': given_hash,
    }


def extract_json(body):
    match = re.search(r'<!--\s*MAP_SET_JSON_START\s*-->(.*?)<!--\s*MAP_SET_JSON_END\s*-->', body or '', re.S)
    if not match:
        raise PublishError('没有找到地图集 JSON 标记（MAP_SET_JSON_START / MAP_SET_JSON_END）')
    text = match.group(1).strip()
    if not text:
        raise PublishError('地图集 JSON 为空')
    try:
        return json.loads(text)
    except Exception as e:
        raise PublishError('地图集 JSON 解析失败：%s' % e)


def write_published(payload, number, author):
    os.makedirs(MAPS_DIR, exist_ok=True)
    map_id = 'issue-%d' % int(number)
    filename = map_id + '.json'
    now = datetime.datetime.now(datetime.timezone.utc).replace(microsecond=0).isoformat().replace('+00:00', 'Z')
    document = dict(payload)
    document['author'] = author
    document['issue'] = int(number)
    document['publishedAt'] = now
    with open(os.path.join(MAPS_DIR, filename), 'w', encoding='utf-8', newline='\n') as f:
        json.dump(document, f, ensure_ascii=False, indent=2)
        f.write('\n')
    index = []
    if os.path.isfile(INDEX_PATH):
        try:
            with open(INDEX_PATH, encoding='utf-8') as f:
                index = json.load(f)
            if not isinstance(index, list):
                index = []
        except Exception:
            index = []
    index = [e for e in index if isinstance(e, dict) and e.get('id') != map_id]
    index.insert(0, {
        'id': map_id,
        'name': document['name'],
        'maps': len(document['maps']),
        'author': author,
        'updatedAt': now,
        'file': 'maps/' + filename,
    })
    with open(INDEX_PATH, 'w', encoding='utf-8', newline='\n') as f:
        json.dump(index, f, ensure_ascii=False, indent=2)
        f.write('\n')
    return map_id


def git_publish(number):
    def run(args):
        p = subprocess.run(['git', '-C', ROOT] + args, capture_output=True, text=True)
        if p.returncode != 0:
            raise PublishError('git %s 失败：%s' % (' '.join(args), (p.stderr or p.stdout).strip()[-400:]))
        return p.stdout.strip()
    run(['config', 'user.name', 'pixel-runner-map-bot'])
    run(['config', 'user.email', 'actions@users.noreply.github.com'])
    run(['add', 'docs/maps'])
    if subprocess.run(['git', '-C', ROOT, 'diff', '--cached', '--quiet']).returncode == 0:
        return
    run(['commit', '-m', 'Publish cloud map set from issue #%d' % int(number)])
    run(['push', 'origin', 'HEAD:main'])


def api(method, path, body=None):
    token = os.environ.get('GITHUB_TOKEN', '')
    repo = os.environ.get('GITHUB_REPOSITORY', 'neco-dot/pixel-runner')
    data = None
    headers = {
        'User-Agent': 'pixel-runner-map-bot',
        'Accept': 'application/vnd.github+json',
        'Authorization': 'Bearer ' + token,
    }
    if body is not None:
        data = json.dumps(body, ensure_ascii=False).encode('utf-8')
        headers['Content-Type'] = 'application/json'
    req = urllib.request.Request('https://api.github.com/repos/%s%s' % (repo, path), data=data, method=method, headers=headers)
    with urllib.request.urlopen(req, timeout=60) as r:
        raw = r.read()
        return json.loads(raw.decode('utf-8')) if raw else None


def notify(number, text, close):
    if not os.environ.get('GITHUB_TOKEN'):
        print('[notify skipped: no GITHUB_TOKEN]', text)
        return
    api('POST', '/issues/%d/comments' % int(number), {'body': text})
    if close:
        api('PATCH', '/issues/%d' % int(number), {'state': 'closed'})


def main():
    args = sys.argv[1:]
    local = None
    if '--local' in args:
        i = args.index('--local')
        if i + 1 >= len(args):
            raise SystemExit('usage: publish-cloud-map.py --local issue.json')
        local = json.load(open(args[i + 1], encoding='utf-8'))
        number = int(local['number'])
        author = local.get('author') or 'local-test'
        body = local.get('body') or ''
        title = local.get('title') or ''
    else:
        event_path = os.environ.get('GITHUB_EVENT_PATH', '')
        if not event_path or not os.path.isfile(event_path):
            raise SystemExit('GITHUB_EVENT_PATH is required')
        event = json.load(open(event_path, encoding='utf-8'))
        issue = event.get('issue')
        if not issue:
            raise SystemExit('not an issue event')
        labels = [l.get('name') for l in issue.get('labels', [])]
        if 'map-submission' not in labels or issue.get('state') != 'open':
            print('Skipping issue (label/state not eligible)')
            return
        number = int(issue['number'])
        author = issue['user']['login']
        body = issue.get('body') or ''
        title = issue.get('title') or ''
    try:
        payload = validate_payload(extract_json(body))
        map_id = write_published(payload, number, author)
        if local is None:
            git_publish(number)
        print('PUBLISHED', map_id, payload['name'], len(payload['maps']), 'maps')
        if local is None:
            notify(number,
                   '已发布到云端地图库：\n\n- 地图集：**%s**\n- 地图数：%d\n- 试玩：<%s/maps.html#%s>\n\n格式校验已通过；通关验证由提交者在本机完成。' % (
                       payload['name'], len(payload['maps']), PAGES, map_id), True)
    except PublishError as e:
        print('PUBLISH_ERROR', e)
        if local is None:
            try:
                notify(number, '暂时无法发布：%s\n\n请在编辑器中修复后用「通关验证」重新验证，或编辑本 issue 中的 JSON 后等待自动重试。' % e, False)
            except Exception as ne:
                print('notify failed:', ne)
        sys.exit(1)


if __name__ == '__main__':
    main()
