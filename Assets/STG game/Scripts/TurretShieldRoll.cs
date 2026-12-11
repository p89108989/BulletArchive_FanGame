using UnityEngine;

// Endless Nightmare 的砲台護盾：砲台出現與每次重生時依階段機率重骰一次，骰中 = 藍或黃的屬性盾 (跟小雞的盾同一套規則)，
// 打完 Boss 回到一般戰鬥時也重骰 (階段變了，砲台算重新出場)。沒骰中或不是無盡模式 = 沒有盾。盾本身由同物件的 ColorShield 擋傷害
[RequireComponent(typeof(ColorShield))]
public class TurretShieldRoll : MonoBehaviour
{
    [SerializeField, Tooltip("骰中時從這些顏色隨機挑一個")] private AttackColor[] colors = { AttackColor.Blue, AttackColor.Yellow };

    private ColorShield shield;
    private DisableOnDeath respawner;
    private CombatPhaseController phaseController;

    private void Awake()
    {
        shield = GetComponent<ColorShield>();
        respawner = GetComponent<DisableOnDeath>();
        phaseController = FindFirstObjectByType<CombatPhaseController>();
    }

    private void OnEnable()
    {
        if (respawner != null) respawner.OnRespawned += Roll;
        if (phaseController != null) phaseController.OnPhaseChanged += HandlePhaseChanged;
    }

    private void OnDisable()
    {
        if (respawner != null) respawner.OnRespawned -= Roll;
        if (phaseController != null) phaseController.OnPhaseChanged -= HandlePhaseChanged;
    }

    private void HandlePhaseChanged(CombatPhase phase)
    {
        if (phase == CombatPhase.Normal) Roll();
    }

    // ColorShield 的 Awake 會先補滿盾，這裡在 Start 才決定要不要留著
    private void Start()
    {
        Roll();
    }

    public void Roll()
    {
        EndlessNightmare.StageSettings settings = EndlessNightmare.Settings;
        if (settings == null || colors.Length == 0 || Random.value >= settings.turretShieldChance)
        {
            shield.Remove();
            return;
        }

        shield.SetColor(colors[Random.Range(0, colors.Length)]);
    }
}
