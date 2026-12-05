using UnityEngine;

// Um tripulante (humano ou bot). Estado e apresentação.
public class CrewMember : MonoBehaviour
{
    public string DisplayName;
    public Color BodyColor;
    public bool IsImpostor;
    public bool IsAlive = true;
    public bool IsHuman;
    public int TasksDone;
    public float KillCooldown;

    public Rigidbody2D Body;
    public SpriteRenderer Renderer;
    public TextMesh Label;

    public void Init(string displayName, Color color, bool isHuman)
    {
        DisplayName = displayName;
        BodyColor = color;
        IsHuman = isHuman;
        Renderer = gameObject.AddComponent<SpriteRenderer>();
        Renderer.sprite = SpriteFactory.Robot(color, new Color(0.75f, 0.95f, 1f));
        Renderer.sortingOrder = 10;
        var col = gameObject.AddComponent<CircleCollider2D>();
        col.radius = 0.32f;
        Body = gameObject.AddComponent<Rigidbody2D>();
        Body.gravityScale = 0f;
        Body.freezeRotation = true;
        Body.collisionDetectionMode = CollisionDetectionMode2D.Continuous;
        var labelGo = new GameObject("Label");
        labelGo.transform.SetParent(transform, false);
        labelGo.transform.localPosition = new Vector3(0f, 0.75f, 0f);
        Label = labelGo.AddComponent<TextMesh>();
        Label.text = displayName;
        Label.fontSize = 48;
        Label.characterSize = 0.09f;
        Label.anchor = TextAnchor.MiddleCenter;
        Label.color = Color.white;
        Label.GetComponent<MeshRenderer>().sortingOrder = 11;
    }

    public void Die()
    {
        IsAlive = false;
        Body.velocity = Vector2.zero;
        Renderer.sprite = SpriteFactory.Body(BodyColor);
        Label.text = "";
        GetComponent<CircleCollider2D>().enabled = false;
    }

    public void Eject()
    {
        IsAlive = false;
        gameObject.SetActive(false);
    }
}
