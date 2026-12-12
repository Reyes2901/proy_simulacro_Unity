using UnityEngine;
using UnityEngine.UI;
using UnityEngine.SceneManagement;
using TMPro;
using FICCT.Core;
using FICCT.Missions;

namespace FICCT.UI
{
    /// <summary>
    /// Se muestra al terminar el simulacro (GameEvents.OnSimulationEnded): éxito/fracaso, razón,
    /// tiempo de evacuación, salvados, evacuados y misiones. Reinicia con el botón o con R.
    /// Congela el juego (timeScale 0). GameManager.RestartScene lo restaura a 1.
    /// </summary>
    public class ResultsScreen : MonoBehaviour
    {
        [SerializeField] GameObject panel;
        [SerializeField] TMP_Text titleLabel;
        [SerializeField] TMP_Text reasonLabel;
        [SerializeField] TMP_Text statsLabel;
        [SerializeField] TMP_Text missionsLabel;
        [SerializeField] Button restartButton;

        static readonly Color Green = new Color(0.25f, 0.95f, 0.4f);
        static readonly Color Red   = new Color(1f, 0.3f, 0.25f);

        bool shown;

        void Awake()
        {
            if (panel != null) panel.SetActive(false);
        }

        void OnEnable()  => GameEvents.OnSimulationEnded += Show;
        void OnDisable() => GameEvents.OnSimulationEnded -= Show;

        void Start()
        {
            if (restartButton != null) restartButton.onClick.AddListener(Restart);
        }

        void Update()
        {
            if (shown && Input.GetKeyDown(KeyCode.R)) Restart();
        }

        // =====================================================
        void Show(EvacResult r)
        {
            if (shown) return;
            shown = true;

            if (panel != null) panel.SetActive(true);

            if (titleLabel != null)
            {
                titleLabel.text = r.success ? "SIMULACRO EXITOSO" : "SIMULACRO FALLIDO";
                titleLabel.color = r.success ? Green : Red;
            }
            if (reasonLabel != null) reasonLabel.text = r.reason;

            int minutes = Mathf.FloorToInt(r.time / 60f);
            int seconds = Mathf.FloorToInt(r.time % 60f);

            var tracker = EvacuationTracker.Instance;
            string evac = tracker != null ? $"{tracker.Evacuated}/{tracker.TotalNpc}" : "-";

            if (statsLabel != null)
            {
                statsLabel.text =
                    "RESULTADOS\n\n" +
                    $"Tiempo de evacuación:  {minutes:00}:{seconds:00}\n" +
                    $"Personas salvadas:  {r.saved}/{r.totalToSave}\n" +
                    $"Personas evacuadas:  {evac}\n" +
                    $"Misiones cumplidas:  {r.missionsDone}/{r.missionsTotal}";
            }

            if (missionsLabel != null)
            {
                var sb = new System.Text.StringBuilder("MISIONES\n\n");
                var mm = MissionManager.Instance;
                if (mm != null)
                {
                    foreach (var m in mm.Missions)
                    {
                        string mark = m.status == MissionStatus.Completed ? "[X]" :
                                      m.status == MissionStatus.Failed    ? "[-]" : "[ ]";
                        sb.AppendLine($"{mark} {m.title}");
                    }
                }
                missionsLabel.text = sb.ToString();
            }

            Cursor.lockState = CursorLockMode.None;
            Cursor.visible = true;
            Time.timeScale = 0f;
        }

        void Restart()
        {
            Time.timeScale = 1f;
            if (GameManager.Instance != null) GameManager.Instance.RestartScene();
            else SceneManager.LoadScene(SceneManager.GetActiveScene().buildIndex);
        }
    }
}