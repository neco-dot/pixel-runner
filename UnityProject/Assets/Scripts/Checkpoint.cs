using UnityEngine;

public class Checkpoint : MonoBehaviour
{
    public int Column;
    public bool Activated { get; private set; }
    SpriteRenderer sr;

    void Awake() { sr = GetComponent<SpriteRenderer>(); }

    public void Activate()
    {
        if (Activated) return;
        Activated = true;
        sr.sprite = PixelArt.checkpoint_on;
    }
}
