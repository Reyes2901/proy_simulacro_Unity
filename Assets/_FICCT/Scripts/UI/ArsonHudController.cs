using UnityEngine;
using UnityEngine.UI;
using TMPro;
using FICCT.Player;

namespace FICCT.UI
{
    /// <summary>
    /// Barra de carga de la iMac. Se oculta si PlayerArson no tiene PC equipada.
    /// </summary>
    public class ArsonHudController : MonoBehaviour
    {
        [Header("Referencias")]
        [SerializeField] PlayerArson playerArson;
        [SerializeField] GameObject  rootGroup;    // objeto que se enciende/apaga
        [SerializeField] Image       chargeFill;
        [SerializeField] TextMeshProUGUI label;

        void Awake()
        {
            if (playerArson == null) playerArson = Object.FindAnyObjectByType<PlayerArson>();
        }

        void Update()
        {
            if (playerArson == null)
            {
                playerArson = Object.FindAnyObjectByType<PlayerArson>();
                if (playerArson == null) { Hide(); return; }
            }

            bool visible = playerArson.HasPc;
            if (rootGroup != null) rootGroup.SetActive(visible);
            if (!visible) return;

            float pct = playerArson.Charge / Mathf.Max(0.0001f, playerArson.ChargeMax);

            if (chargeFill != null)
            {
                chargeFill.fillAmount = pct;
                chargeFill.color = Color.Lerp(
                    new Color(0.85f, 0.15f, 0.10f),
                    new Color(1.00f, 0.60f, 0.10f),
                    pct);
            }

            if (label != null)
            {
                if (pct <= 0f)       label.text = "iMac sin batería";
                else if (pct < 0.25f) label.text = $"iMac {Mathf.RoundToInt(pct * 100)}% (baja)";
                else                  label.text = $"iMac {Mathf.RoundToInt(pct * 100)}%";
            }
        }

        void Hide()
        {
            if (rootGroup != null) rootGroup.SetActive(false);
        }
    }
}