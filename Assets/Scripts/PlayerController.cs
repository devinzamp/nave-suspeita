using UnityEngine;

// Controle do jogador humano: WASD/setas e joystick de toque simples.
public class PlayerController : MonoBehaviour
{
    public CrewMember Self;
    public GameManager Game;
    public float Speed = 3.4f;

    private Vector2 _touchDir;

    private void Update()
    {
        if (Self == null || !Self.IsAlive || Game == null || Game.Phase != GamePhase.Playing)
        {
            if (Self != null && Self.Body != null) Self.Body.velocity = Vector2.zero;
            return;
        }

        Vector2 dir = new Vector2(Input.GetAxisRaw("Horizontal"), Input.GetAxisRaw("Vertical"));
        if (Input.touchCount > 0)
        {
            Touch t = Input.GetTouch(0);
            if (t.position.x < Screen.width * 0.45f)
            {
                Vector2 center = new Vector2(Screen.width * 0.22f, Screen.height * 0.22f);
                _touchDir = (t.position - center) / 80f;
                if (_touchDir.magnitude > 1f) _touchDir.Normalize();
                dir = _touchDir;
            }
        }
        else
        {
            _touchDir = Vector2.zero;
        }

        Self.Body.velocity = dir.normalized * Speed * Mathf.Min(1f, dir.magnitude + 0.0001f);
        if (dir.magnitude > 0.01f) Self.Body.velocity = dir.normalized * Speed;
    }
}
