using UnityEngine;

// Estação de tarefa da nave. Tripulantes completam o minigame para avançar
// a barra de tarefas; o impostor finge trabalhar.
public class TaskStation : MonoBehaviour
{
    public string TaskName;
    public Vector2 Position => transform.position;

    public void Init(string taskName, Color color)
    {
        TaskName = taskName;
        var sr = gameObject.AddComponent<SpriteRenderer>();
        sr.sprite = SpriteFactory.Solid(color);
        sr.sortingOrder = 5;
        transform.localScale = new Vector3(0.9f, 0.9f, 1f);
        var labelGo = new GameObject("Label");
        labelGo.transform.SetParent(transform, false);
        labelGo.transform.localPosition = new Vector3(0f, 0.8f, 0f);
        var label = labelGo.AddComponent<TextMesh>();
        label.text = taskName;
        label.fontSize = 40;
        label.characterSize = 0.08f;
        label.anchor = TextAnchor.MiddleCenter;
        label.color = Color.yellow;
        label.GetComponent<MeshRenderer>().sortingOrder = 6;
    }
}
