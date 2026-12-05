using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

public enum GamePhase { Playing, Meeting, Ended }

// Regras do jogo de dedução social: tarefas, abates, denúncias, votação e vitória.
public class GameManager : MonoBehaviour
{
    public GamePhase Phase = GamePhase.Playing;
    public List<CrewMember> Members = new List<CrewMember>();
    public List<TaskStation> Tasks = new List<TaskStation>();
    public CrewMember Human;
    public CrewMember Impostor;
    public int TasksRequired = 14;
    public int TasksCompleted;
    public List<Vector2> RoomPoints = new List<Vector2>();

    private Text _hudText;
    private Text _roleText;
    private Button _useButton;
    private Button _killButton;
    private Button _reportButton;
    private GameObject _taskPanel;
    private Image _taskFill;
    private float _taskProgress;
    private TaskStation _activeTask;
    private GameObject _votePanel;
    private GameObject _endPanel;
    private Text _endText;

    public static Font UiFont()
    {
        Font f = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
        if (f == null) f = Resources.GetBuiltinResource<Font>("Arial.ttf");
        return f;
    }

    public void Setup(List<CrewMember> members, List<TaskStation> tasks, List<Vector2> roomPoints)
    {
        Members = members;
        Tasks = tasks;
        RoomPoints = roomPoints;
        Human = members.Find(m => m.IsHuman);
        Impostor = members[Random.Range(0, members.Count)];
        Impostor.IsImpostor = true;
        Impostor.KillCooldown = 8f;
        BuildHud();
        UpdateHud();
    }

    private void Update()
    {
        if (Phase != GamePhase.Playing) return;
        foreach (CrewMember m in Members)
            if (m.KillCooldown > 0f) m.KillCooldown -= Time.deltaTime;

        if (_activeTask != null)
        {
            _taskProgress += Time.deltaTime / 3f;
            _taskFill.fillAmount = Mathf.Clamp01(_taskProgress);
            if (_taskProgress >= 1f)
            {
                CompleteTask(Human);
                CloseTask();
            }
        }
        RefreshButtons();
    }

    // ---------- consultas para bots e jogador ----------

    public Vector2 RandomRoomPoint()
    {
        return RoomPoints[Random.Range(0, RoomPoints.Count)];
    }

    public TaskStation RandomTask()
    {
        return Tasks[Random.Range(0, Tasks.Count)];
    }

    public CrewMember NearestBody(Vector2 from, float radius)
    {
        CrewMember best = null;
        float bestDist = radius;
        foreach (CrewMember m in Members)
        {
            if (m.IsAlive) continue;
            float d = Vector2.Distance(from, m.transform.position);
            if (d < bestDist) { bestDist = d; best = m; }
        }
        return best;
    }

    public CrewMember NearestAliveCrew(Vector2 from, CrewMember exclude)
    {
        CrewMember best = null;
        float bestDist = float.MaxValue;
        foreach (CrewMember m in Members)
        {
            if (!m.IsAlive || m == exclude || m.IsImpostor) continue;
            float d = Vector2.Distance(from, m.transform.position);
            if (d < bestDist) { bestDist = d; best = m; }
        }
        return best;
    }

    public int CountWitnesses(Vector2 at, CrewMember exclude, float radius)
    {
        int count = 0;
        foreach (CrewMember m in Members)
        {
            if (!m.IsAlive || m == exclude) continue;
            if (Vector2.Distance(at, m.transform.position) < radius) count++;
        }
        return count;
    }

    // ---------- ações ----------

    public void CompleteTask(CrewMember who)
    {
        if (Phase != GamePhase.Playing || who.IsImpostor) return;
        who.TasksDone++;
        TasksCompleted++;
        UpdateHud();
        if (TasksCompleted >= TasksRequired) EndGame(true, "Todas as tarefas foram concluídas.");
    }

    public void Kill(CrewMember killer, CrewMember victim)
    {
        if (Phase != GamePhase.Playing || !victim.IsAlive) return;
        victim.Die();
        killer.KillCooldown = 18f;
        CheckWin();
    }

    public void ReportBody(CrewMember reporter, CrewMember body)
    {
        if (Phase != GamePhase.Playing) return;
        StartMeeting($"{reporter.DisplayName} denunciou o corpo de {body.DisplayName}.");
    }

    private void CheckWin()
    {
        int aliveCrew = 0;
        foreach (CrewMember m in Members) if (m.IsAlive && !m.IsImpostor) aliveCrew++;
        if (!Impostor.IsAlive) EndGame(true, "O sabotador foi ejetado.");
        else if (aliveCrew <= 1) EndGame(false, "O sabotador dominou a nave.");
    }

    // ---------- reunião e votação ----------

    private void StartMeeting(string reason)
    {
        Phase = GamePhase.Meeting;
        foreach (CrewMember m in Members) if (m.Body != null) m.Body.velocity = Vector2.zero;
        CloseTask();
        _votePanel.SetActive(true);
        Transform list = _votePanel.transform.Find("List");
        foreach (Transform child in list) Destroy(child.gameObject);
        _votePanel.transform.Find("Reason").GetComponent<Text>().text = reason + "\nVote em quem você suspeita:";
        foreach (CrewMember m in Members)
        {
            if (!m.IsAlive) continue;
            CrewMember target = m;
            Button b = MakeButton(list, target.DisplayName, () => ResolveVotes(target));
            b.GetComponentInChildren<Text>().color = Color.black;
        }
        Button skip = MakeButton(list, "Pular voto", () => ResolveVotes(null));
        skip.GetComponentInChildren<Text>().color = Color.black;
    }

    private void ResolveVotes(CrewMember humanVote)
    {
        var tally = new Dictionary<CrewMember, int>();
        if (humanVote != null) tally[humanVote] = 1;
        foreach (CrewMember m in Members)
        {
            if (!m.IsAlive || m.IsHuman) continue;
            CrewMember pick = BotVote(m);
            if (pick == null) continue;
            tally[pick] = tally.ContainsKey(pick) ? tally[pick] + 1 : 1;
        }
        CrewMember ejected = null;
        int best = 0;
        bool tie = false;
        foreach (var kv in tally)
        {
            if (kv.Value > best) { best = kv.Value; ejected = kv.Key; tie = false; }
            else if (kv.Value == best) { tie = true; }
        }
        _votePanel.SetActive(false);
        if (ejected != null && !tie)
        {
            bool wasImpostor = ejected.IsImpostor;
            ejected.Eject();
            if (wasImpostor) { EndGame(true, $"{ejected.DisplayName} era o sabotador e foi ejetado."); return; }
            StartCoroutine(ResumeAfter($"{ejected.DisplayName} não era o sabotador."));
        }
        else
        {
            StartCoroutine(ResumeAfter("Ninguém foi ejetado."));
        }
        CheckWin();
    }

    private CrewMember BotVote(CrewMember voter)
    {
        // Bots votam com viés: quem estava perto do corpo e aleatoriedade.
        CrewMember body = NearestBody(voter.transform.position, 6f);
        CrewMember best = null;
        float bestScore = -1f;
        foreach (CrewMember m in Members)
        {
            if (!m.IsAlive || m == voter) continue;
            float score = Random.value;
            if (body != null) score += 2f / (1f + Vector2.Distance(m.transform.position, body.transform.position));
            if (voter.IsImpostor && !m.IsImpostor) score += 0.4f;
            if (score > bestScore) { bestScore = score; best = m; }
        }
        return Random.value < 0.15f ? null : best;
    }

    private IEnumerator ResumeAfter(string message)
    {
        _hudText.text = message;
        yield return new WaitForSeconds(2f);
        if (Phase != GamePhase.Ended)
        {
            Phase = GamePhase.Playing;
            UpdateHud();
        }
    }

    private void EndGame(bool crewWon, string reason)
    {
        if (Phase == GamePhase.Ended) return;
        Phase = GamePhase.Ended;
        _votePanel.SetActive(false);
        CloseTask();
        _endPanel.SetActive(true);
        _endText.text = (crewWon ? "VITÓRIA DA TRIPULAÇÃO" : "VITÓRIA DO SABOTADOR") + "\n" + reason +
                        $"\nO sabotador era {Impostor.DisplayName}.";
    }

    // ---------- HUD ----------

    private void BuildHud()
    {
        var canvasGo = new GameObject("Canvas");
        var canvas = canvasGo.AddComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvasGo.AddComponent<CanvasScaler>().uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        canvasGo.GetComponent<CanvasScaler>().referenceResolution = new Vector2(1080, 1920);
        canvasGo.AddComponent<GraphicRaycaster>();

        _hudText = MakeText(canvasGo.transform, "", 34, new Vector2(0.5f, 0.96f), new Vector2(900, 60));
        _roleText = MakeText(canvasGo.transform, "", 30, new Vector2(0.5f, 0.90f), new Vector2(900, 50));

        _useButton = MakeButton(canvasGo.transform, "USAR", OnUse);
        Place(_useButton, new Vector2(0.82f, 0.18f), new Vector2(180, 110));
        _killButton = MakeButton(canvasGo.transform, "ABATER", OnKill);
        Place(_killButton, new Vector2(0.82f, 0.30f), new Vector2(180, 110));
        _reportButton = MakeButton(canvasGo.transform, "DENUNCIAR", OnReport);
        Place(_reportButton, new Vector2(0.82f, 0.42f), new Vector2(200, 110));

        _taskPanel = MakePanel(canvasGo.transform, new Vector2(0.5f, 0.5f), new Vector2(760, 420));
        MakeText(_taskPanel.transform, "Segure para concluir a tarefa", 34, new Vector2(0.5f, 0.8f), new Vector2(700, 60));
        var bg = MakeImage(_taskPanel.transform, new Vector2(0.5f, 0.55f), new Vector2(640, 50), Color.gray);
        _taskFill = MakeImage(_taskPanel.transform, new Vector2(0.5f, 0.55f), new Vector2(640, 50), Color.green);
        _taskFill.type = Image.Type.Filled;
        _taskFill.fillMethod = Image.FillMethod.Horizontal;
        _taskFill.fillAmount = 0f;
        Button close = MakeButton(_taskPanel.transform, "Fechar", CloseTask);
        Place(close, new Vector2(0.5f, 0.2f), new Vector2(220, 90));
        _taskPanel.SetActive(false);

        _votePanel = MakePanel(canvasGo.transform, new Vector2(0.5f, 0.5f), new Vector2(820, 1100));
        var reason = MakeText(_votePanel.transform, "", 32, new Vector2(0.5f, 0.9f), new Vector2(760, 140));
        reason.gameObject.name = "Reason";
        var list = new GameObject("List");
        list.transform.SetParent(_votePanel.transform, false);
        var rt = list.AddComponent<RectTransform>();
        rt.anchorMin = new Vector2(0.08f, 0.08f);
        rt.anchorMax = new Vector2(0.92f, 0.78f);
        rt.offsetMin = Vector2.zero;
        rt.offsetMax = Vector2.zero;
        var layout = list.AddComponent<VerticalLayoutGroup>();
        layout.spacing = 12f;
        layout.childForceExpandHeight = false;
        _votePanel.SetActive(false);

        _endPanel = MakePanel(canvasGo.transform, new Vector2(0.5f, 0.5f), new Vector2(820, 520));
        _endText = MakeText(_endPanel.transform, "", 36, new Vector2(0.5f, 0.62f), new Vector2(760, 260));
        Button again = MakeButton(_endPanel.transform, "Jogar de novo", () => SceneManager.LoadScene(0));
        Place(again, new Vector2(0.5f, 0.2f), new Vector2(300, 100));
        _endPanel.SetActive(false);
    }

    private void UpdateHud()
    {
        _hudText.text = $"Tarefas: {TasksCompleted}/{TasksRequired}";
        _roleText.text = Human.IsImpostor ? "Você é o SABOTADOR" : "Você é TRIPULANTE";
        _roleText.color = Human.IsImpostor ? Color.red : Color.cyan;
    }

    private void RefreshButtons()
    {
        TaskStation near = NearestTask(Human.transform.position, 1.2f);
        _useButton.gameObject.SetActive(near != null && _activeTask == null);
        CrewMember prey = Human.IsImpostor ? NearestAliveCrew(Human.transform.position, Human) : null;
        _killButton.gameObject.SetActive(prey != null && Vector2.Distance(Human.transform.position, prey.transform.position) < 1.2f && Human.KillCooldown <= 0f);
        _reportButton.gameObject.SetActive(NearestBody(Human.transform.position, 1.6f) != null);
    }

    private TaskStation NearestTask(Vector2 from, float radius)
    {
        TaskStation best = null;
        float bestDist = radius;
        foreach (TaskStation t in Tasks)
        {
            float d = Vector2.Distance(from, t.Position);
            if (d < bestDist) { bestDist = d; best = t; }
        }
        return best;
    }

    private void OnUse()
    {
        TaskStation near = NearestTask(Human.transform.position, 1.2f);
        if (near == null) return;
        if (Human.IsImpostor) return; // sabotador finge: sem minigame
        _activeTask = near;
        _taskProgress = 0f;
        _taskPanel.SetActive(true);
    }

    private void CloseTask()
    {
        _activeTask = null;
        if (_taskPanel != null) _taskPanel.SetActive(false);
    }

    private void OnKill()
    {
        CrewMember prey = NearestAliveCrew(Human.transform.position, Human);
        if (prey != null && Vector2.Distance(Human.transform.position, prey.transform.position) < 1.2f)
            Kill(Human, prey);
    }

    private void OnReport()
    {
        CrewMember body = NearestBody(Human.transform.position, 1.6f);
        if (body != null) ReportBody(Human, body);
    }

    // ---------- helpers de UI ----------

    private static void Place(Component c, Vector2 anchor, Vector2 size)
    {
        var rt = c.GetComponent<RectTransform>();
        rt.anchorMin = anchor;
        rt.anchorMax = anchor;
        rt.sizeDelta = size;
        rt.anchoredPosition = Vector2.zero;
    }

    private static Text MakeText(Transform parent, string text, int size, Vector2 anchor, Vector2 sizeDelta)
    {
        var go = new GameObject("Text");
        go.transform.SetParent(parent, false);
        var t = go.AddComponent<Text>();
        t.text = text;
        t.font = UiFont();
        t.fontSize = size;
        t.alignment = TextAnchor.MiddleCenter;
        t.color = Color.white;
        Place(t, anchor, sizeDelta);
        return t;
    }

    private static Image MakeImage(Transform parent, Vector2 anchor, Vector2 size, Color color)
    {
        var go = new GameObject("Image");
        go.transform.SetParent(parent, false);
        var img = go.AddComponent<Image>();
        img.color = color;
        Place(img, anchor, size);
        return img;
    }

    private static GameObject MakePanel(Transform parent, Vector2 anchor, Vector2 size)
    {
        var go = new GameObject("Panel");
        go.transform.SetParent(parent, false);
        var img = go.AddComponent<Image>();
        img.color = new Color(0.08f, 0.1f, 0.18f, 0.95f);
        Place(img, anchor, size);
        return go;
    }

    private static Button MakeButton(Transform parent, string label, UnityEngine.Events.UnityAction onClick)
    {
        var go = new GameObject("Button");
        go.transform.SetParent(parent, false);
        var img = go.AddComponent<Image>();
        img.color = new Color(0.85f, 0.88f, 0.95f);
        var b = go.AddComponent<Button>();
        b.onClick.AddListener(onClick);
        var t = MakeText(go.transform, label, 30, new Vector2(0.5f, 0.5f), new Vector2(400, 80));
        t.color = Color.black;
        var rt = go.GetComponent<RectTransform>();
        rt.sizeDelta = new Vector2(360, 84);
        return b;
    }
}
