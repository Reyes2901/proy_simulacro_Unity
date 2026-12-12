using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using TMPro;
using FICCT.Core;
using FICCT.Player;
using FICCT.Missions;
using FICCT.Fire;

namespace FICCT.UI
{
    /// <summary>
    /// HUD del simulacro: vida, cronómetro, estado, contadores, misiones, carga del extintor,
    /// mensajes temporales y destello rojo al recibir daño. Visible solo en Normal/Alarm.
    /// </summary>
    public class HudController : MonoBehaviour
    {
        [Header("Raíz")]
        [SerializeField] GameObject root;

        [Header("Vida")]
        [SerializeField] RectTransform healthFill;
        [SerializeField] Image healthFillImage;
        [SerializeField] TMP_Text healthLabel;
        [SerializeField] Image damageFlash;

        [Header("Textos")]
        [SerializeField] TMP_Text timerLabel;
        [SerializeField] TMP_Text stateLabel;
        [SerializeField] TMP_Text countersLabel;
        [SerializeField] TMP_Text missionsLabel;
        [SerializeField] TMP_Text messageLabel;

        [Header("Extintor")]
        [SerializeField] GameObject extinguisherRoot;
        [SerializeField] RectTransform extinguisherFill;

        [Header("Mensajes")]
        [SerializeField] float messageSeconds = 3f;

        GameManager gm;
        PlayerHealth health;
        EvacuationTracker tracker;
        MissionManager missions;
        Extinguisher extinguisher;

        readonly Queue<string> pending = new Queue<string>();
        float messageUntil;
        float lastHealth = -1f;
        float flashAlpha;
        float nextRefresh;

        static readonly Color Calm  = new Color(0.8f, 0.9f, 1f);
        static readonly Color Alarm = new Color(1f, 0.3f, 0.2f);

        // =====================================================
        void Start()
        {
            gm           = GameManager.Instance;
            health       = FindAnyObjectByType<PlayerHealth>();
            tracker      = EvacuationTracker.Instance != null ? EvacuationTracker.Instance : FindAnyObjectByType<EvacuationTracker>();
            missions     = MissionManager.Instance != null ? MissionManager.Instance : FindAnyObjectByType<MissionManager>();
            extinguisher = FindAnyObjectByType<Extinguisher>();

            if (gm != null)           { gm.OnStateChanged += HandleState; HandleState(gm.State); }
            else if (root != null)    root.SetActive(true);
            if (health != null)       health.OnHealthChanged += HandleHealth;
            if (tracker != null)      tracker.OnCountChanged += RefreshCounters;
            if (missions != null)     missions.OnMissionsChanged += RefreshMissions;
            if (extinguisher != null) { extinguisher.OnChargeChanged += HandleCharge; extinguisher.OnHint += ShowMessage; }

            GameEvents.OnAlarmStarted      += HandleAlarm;
            GameEvents.OnRouteBlocked      += HandleRouteBlocked;
            GameEvents.OnPersonSaved       += HandlePersonSaved;
            GameEvents.OnMissionCompleted  += HandleMissionCompleted;

            if (extinguisherRoot != null) extinguisherRoot.SetActive(false);
            if (damageFlash != null) damageFlash.color = new Color(0.8f, 0f, 0f, 0f);
            SetHealthBar(1f, 100f);
            RefreshCounters();
            RefreshMissions();
        }

        void OnDestroy()
        {
            if (gm != null)           gm.OnStateChanged -= HandleState;
            if (health != null)       health.OnHealthChanged -= HandleHealth;
            if (tracker != null)      tracker.OnCountChanged -= RefreshCounters;
            if (missions != null)     missions.OnMissionsChanged -= RefreshMissions;
            if (extinguisher != null) { extinguisher.OnChargeChanged -= HandleCharge; extinguisher.OnHint -= ShowMessage; }

            GameEvents.OnAlarmStarted      -= HandleAlarm;
            GameEvents.OnRouteBlocked      -= HandleRouteBlocked;
            GameEvents.OnPersonSaved       -= HandlePersonSaved;
            GameEvents.OnMissionCompleted  -= HandleMissionCompleted;
        }

        // =====================================================
        void Update()
        {
            UpdateTimer();
            UpdateMessages();

            if (damageFlash != null && flashAlpha > 0f)
            {
                flashAlpha = Mathf.MoveTowards(flashAlpha, 0f, Time.unscaledDeltaTime * 1.2f);
                var c = damageFlash.color; c.a = flashAlpha; damageFlash.color = c;
            }

            if (Time.unscaledTime >= nextRefresh)
            {
                nextRefresh = Time.unscaledTime + 0.5f;
                RefreshCounters();   // por si el total de NPC cambió
            }
        }

        void UpdateTimer()
        {
            if (gm == null) return;

            float t = gm.ElapsedTime;
            if (timerLabel != null)
                timerLabel.text = $"{Mathf.FloorToInt(t / 60f):00}:{Mathf.FloorToInt(t % 60f):00}";

            if (stateLabel != null)
            {
                if (gm.State == GameState.Alarm)
                {
                    stateLabel.text = "¡ALARMA! EVACÚA";
                    stateLabel.color = Alarm;
                }
                else
                {
                    stateLabel.text = $"Alarma automática en {Mathf.Max(0f, gm.PreAlarmTime - t):0} s";
                    stateLabel.color = Calm;
                }
            }
        }

        void UpdateMessages()
        {
            if (messageLabel == null) return;

            if (Time.unscaledTime >= messageUntil)
            {
                if (pending.Count > 0)
                {
                    messageLabel.text = pending.Dequeue();
                    messageUntil = Time.unscaledTime + messageSeconds;
                }
                else messageLabel.text = "";
            }
        }

        // =====================================================
        //  Handlers
        // =====================================================
        void HandleState(GameState state)
        {
            if (root != null) root.SetActive(state == GameState.Normal || state == GameState.Alarm);
        }

        void HandleHealth(float current, float max)
        {
            if (lastHealth >= 0f && current < lastHealth - 0.01f)
                flashAlpha = Mathf.Min(0.45f, flashAlpha + 0.25f);
            lastHealth = current;
            SetHealthBar(max > 0f ? current / max : 0f, current);
        }

        void SetHealthBar(float ratio, float value)
        {
            ratio = Mathf.Clamp01(ratio);
            if (healthFill != null) healthFill.anchorMax = new Vector2(ratio, 1f);
            if (healthFillImage != null) healthFillImage.color = Color.Lerp(new Color(0.9f, 0.15f, 0.1f), new Color(0.2f, 0.85f, 0.3f), ratio);
            if (healthLabel != null) healthLabel.text = Mathf.CeilToInt(value).ToString();
        }

        void HandleCharge(float charge, float max)
        {
            if (extinguisherRoot != null && !extinguisherRoot.activeSelf) extinguisherRoot.SetActive(true);
            if (extinguisherFill != null) extinguisherFill.anchorMax = new Vector2(max > 0f ? Mathf.Clamp01(charge / max) : 0f, 1f);
        }

        void RefreshCounters()
        {
            if (countersLabel == null) return;

            string evac  = tracker != null ? $"{tracker.Evacuated}/{tracker.TotalNpc}" : "-";
            string saved = missions != null ? $"{missions.SavedCount}/{missions.TotalTrapped}" : "-";
            countersLabel.text = $"Evacuados  {evac}\nSalvados  {saved}";
        }

        void RefreshMissions()
        {
            RefreshCounters();
            if (missionsLabel == null) return;

            var sb = new System.Text.StringBuilder("MISIONES\n");
            if (missions != null)
            {
                foreach (var m in missions.Missions)
                {
                    string mark = m.status == MissionStatus.Completed ? "[X]" :
                                  m.status == MissionStatus.Failed    ? "[-]" : "[ ]";
                    sb.AppendLine($"{mark} {m.title}");
                }
            }
            missionsLabel.text = sb.ToString();
        }

        void HandleAlarm()                        => ShowMessage("¡ALARMA! Evacúa el edificio");
        void HandleRouteBlocked(Transform t)      => ShowMessage("Ruta bloqueada: usa la salida de emergencia");
        void HandlePersonSaved(GameObject person) => ShowMessage("Persona salvada");

        void HandleMissionCompleted(string id)
        {
            string title = id;
            if (missions != null)
                foreach (var m in missions.Missions) if (m.id == id) { title = m.title; break; }
            ShowMessage($"Misión cumplida: {title}");
        }

        void ShowMessage(string text)
        {
            if (!string.IsNullOrEmpty(text)) pending.Enqueue(text);
        }
    }
}