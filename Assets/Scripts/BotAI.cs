using System.Collections.Generic;
using UnityEngine;

// IA dos bots: tripulantes vão às tarefas; o impostor caça isolados.
public class BotAI : MonoBehaviour
{
    public CrewMember Self;
    public GameManager Game;

    private Vector2 _target;
    private float _thinkTimer;
    private float _taskTimer;
    private TaskStation _currentTask;

    private void Start()
    {
        _target = transform.position;
    }

    private void Update()
    {
        if (Self == null || !Self.IsAlive || Game == null || Game.Phase != GamePhase.Playing)
        {
            if (Self != null && Self.Body != null) Self.Body.velocity = Vector2.zero;
            return;
        }

        _thinkTimer -= Time.deltaTime;
        if (_thinkTimer <= 0f)
        {
            _thinkTimer = Random.Range(0.6f, 1.4f);
            Think();
        }

        if (_currentTask != null && Vector2.Distance(transform.position, _currentTask.Position) < 0.8f)
        {
            Self.Body.velocity = Vector2.zero;
            _taskTimer -= Time.deltaTime;
            if (_taskTimer <= 0f)
            {
                if (!Self.IsImpostor) Game.CompleteTask(Self);
                _currentTask = null;
                _target = Game.RandomRoomPoint();
            }
            return;
        }

        Vector2 dir = (_target - (Vector2)transform.position);
        if (dir.magnitude < 0.3f) _target = Game.RandomRoomPoint();
        Self.Body.velocity = dir.normalized * (Self.IsImpostor ? 3.1f : 2.7f);
    }

    private void Think()
    {
        // Reporta corpo próximo.
        CrewMember body = Game.NearestBody(transform.position, 1.6f);
        if (body != null && !Self.IsImpostor)
        {
            Game.ReportBody(Self, body);
            return;
        }

        if (Self.IsImpostor)
        {
            CrewMember prey = Game.NearestAliveCrew(transform.position, Self);
            if (prey != null && Self.KillCooldown <= 0f)
            {
                int witnesses = Game.CountWitnesses(prey.transform.position, Self, 3.2f);
                if (witnesses == 0 && Vector2.Distance(transform.position, prey.transform.position) < 1.1f)
                {
                    Game.Kill(Self, prey);
                    _target = Game.RandomRoomPoint();
                    return;
                }
                if (witnesses == 0)
                {
                    _target = prey.transform.position;
                    return;
                }
            }
            _target = Game.RandomRoomPoint();
            return;
        }

        // Tripulante: vai para uma tarefa.
        _currentTask = Game.RandomTask();
        _taskTimer = Random.Range(2.5f, 4.5f);
        _target = _currentTask.Position;
    }
}
