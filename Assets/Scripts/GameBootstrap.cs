using System.Collections.Generic;
using UnityEngine;

// Monta a partida inteira por código: nave, salas, tarefas, jogadores e câmera.
public class GameBootstrap : MonoBehaviour
{
    private Transform _cameraTarget;

    private void Start()
    {
        BuildCamera();
        List<Vector2> roomPoints = BuildShip();
        List<TaskStation> tasks = BuildTasks(roomPoints);
        List<CrewMember> members = BuildCrew(roomPoints);

        var managerGo = new GameObject("GameManager");
        var game = managerGo.AddComponent<GameManager>();
        game.Setup(members, tasks, roomPoints);

        foreach (CrewMember m in members)
        {
            if (m.IsHuman)
            {
                var pc = m.gameObject.AddComponent<PlayerController>();
                pc.Self = m;
                pc.Game = game;
                _cameraTarget = m.transform;
            }
            else
            {
                var ai = m.gameObject.AddComponent<BotAI>();
                ai.Self = m;
                ai.Game = game;
            }
        }
    }

    private void LateUpdate()
    {
        if (_cameraTarget == null) return;
        Vector3 pos = _cameraTarget.position;
        Camera.main.transform.position = new Vector3(pos.x, pos.y, -10f);
    }

    private void BuildCamera()
    {
        var camGo = new GameObject("Main Camera");
        camGo.tag = "MainCamera";
        var cam = camGo.AddComponent<Camera>();
        cam.orthographic = true;
        cam.orthographicSize = 6f;
        cam.backgroundColor = new Color(0.02f, 0.02f, 0.06f);
        camGo.AddComponent<AudioListener>();
        camGo.transform.position = new Vector3(0f, 0f, -10f);
    }

    private List<Vector2> BuildShip()
    {
        var points = new List<Vector2>();
        // Piso da nave.
        var floor = new GameObject("Floor");
        var fsr = floor.AddComponent<SpriteRenderer>();
        fsr.sprite = SpriteFactory.Solid(new Color(0.16f, 0.18f, 0.26f));
        fsr.sortingOrder = 0;
        floor.transform.localScale = new Vector3(34f, 22f, 1f);

        // Salas (centros navegáveis) e paredes simples em grade.
        Vector2[] rooms =
        {
            new Vector2(-12f, 7f), new Vector2(0f, 7f), new Vector2(12f, 7f),
            new Vector2(-12f, 0f), new Vector2(0f, 0f), new Vector2(12f, 0f),
            new Vector2(-12f, -7f), new Vector2(0f, -7f), new Vector2(12f, -7f)
        };
        points.AddRange(rooms);
        foreach (Vector2 r in rooms) RoomLabel(r);

        Wall(new Vector2(0f, 10.2f), new Vector2(34f, 0.5f));
        Wall(new Vector2(0f, -10.2f), new Vector2(34f, 0.5f));
        Wall(new Vector2(-16.8f, 0f), new Vector2(0.5f, 21f));
        Wall(new Vector2(16.8f, 0f), new Vector2(0.5f, 21f));
        // Divisórias com vãos (portas).
        Wall(new Vector2(-6f, 5.2f), new Vector2(0.4f, 4f));
        Wall(new Vector2(-6f, -5.2f), new Vector2(0.4f, 4f));
        Wall(new Vector2(6f, 5.2f), new Vector2(0.4f, 4f));
        Wall(new Vector2(6f, -5.2f), new Vector2(0.4f, 4f));
        Wall(new Vector2(-10f, 3.4f), new Vector2(6f, 0.4f));
        Wall(new Vector2(10f, 3.4f), new Vector2(6f, 0.4f));
        Wall(new Vector2(-10f, -3.4f), new Vector2(6f, 0.4f));
        Wall(new Vector2(10f, -3.4f), new Vector2(6f, 0.4f));
        return points;
    }

    private void RoomLabel(Vector2 at)
    {
        var go = new GameObject("Room");
        go.transform.position = new Vector3(at.x, at.y + 2.6f, 0f);
        var label = go.AddComponent<TextMesh>();
        label.text = "SALA";
        label.fontSize = 36;
        label.characterSize = 0.07f;
        label.anchor = TextAnchor.MiddleCenter;
        label.color = new Color(0.6f, 0.7f, 0.9f);
    }

    private void Wall(Vector2 at, Vector2 size)
    {
        var go = new GameObject("Wall");
        go.transform.position = new Vector3(at.x, at.y, 0f);
        go.transform.localScale = new Vector3(size.x, size.y, 1f);
        var sr = go.AddComponent<SpriteRenderer>();
        sr.sprite = SpriteFactory.Solid(new Color(0.35f, 0.4f, 0.55f));
        sr.sortingOrder = 4;
        go.AddComponent<BoxCollider2D>();
    }

    private List<TaskStation> BuildTasks(List<Vector2> rooms)
    {
        var tasks = new List<TaskStation>();
        string[] names = { "Fios", "Combustível", "Reator", "Oxigênio", "Comunicações", "Escudos", "Navegação", "MedBay", "Motores" };
        Color[] colors =
        {
            Color.yellow, new Color(1f, 0.65f, 0f), Color.red, Color.cyan, Color.magenta,
            Color.blue, Color.green, Color.white, Color.gray
        };
        for (int i = 0; i < rooms.Count; i++)
        {
            var go = new GameObject("Task_" + names[i]);
            go.transform.position = new Vector3(rooms[i].x, rooms[i].y, 0f);
            var station = go.AddComponent<TaskStation>();
            station.Init(names[i], colors[i % colors.Length]);
            tasks.Add(station);
        }
        return tasks;
    }

    private List<CrewMember> BuildCrew(List<Vector2> rooms)
    {
        var members = new List<CrewMember>();
        string[] names = { "Você", "Bolt", "Vega", "Orbe", "Lume", "Nix", "Atlas", "Pira" };
        Color[] colors =
        {
            new Color(0.2f, 0.5f, 1f), new Color(1f, 0.3f, 0.3f), new Color(0.3f, 1f, 0.4f),
            new Color(1f, 0.85f, 0.2f), new Color(0.9f, 0.4f, 1f), new Color(0.3f, 0.9f, 0.9f),
            new Color(1f, 0.6f, 0.2f), new Color(0.95f, 0.95f, 0.95f)
        };
        for (int i = 0; i < names.Length; i++)
        {
            var go = new GameObject(names[i]);
            Vector2 spawn = rooms[i % rooms.Count] + new Vector2(Random.Range(-1f, 1f), Random.Range(-1f, 1f));
            go.transform.position = new Vector3(spawn.x, spawn.y, 0f);
            var member = go.AddComponent<CrewMember>();
            member.Init(names[i], colors[i], i == 0);
            members.Add(member);
        }
        return members;
    }
}
