using UnityEngine;

public class AfterImage : MonoBehaviour
{
    public float lifeTime = 0.3f;

    private SpriteRenderer sr;
    private Color color;

    void Start()
    {
        sr = GetComponent<SpriteRenderer>();
        color = sr.color;
    }

    void Update()
    {
        lifeTime -= Time.deltaTime;

        color.a = lifeTime / 0.3f;
        sr.color = color;

        if (lifeTime <= 0)
        {
            Destroy(gameObject);
        }
    }
}