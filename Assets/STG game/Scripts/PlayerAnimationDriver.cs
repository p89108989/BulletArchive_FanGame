using UnityEngine;

// 把玩家狀態轉成 Animator 參數：雷射發射中 → IsAttacking (上半身射擊層)，死亡 → IsDead (死亡動畫)，
// 三連射每組開始 → Volley (上半身每組播一次射擊動作)，發動無人機轟炸 → ExSkill (上半身 EX 施放動作)，勝利 → Victory (勝利動作)。
// Arisu：F 能量球期間 → BurstLob (Public01)，Q 全彈發射 → FullBurstStart 觸發 + 期間 FullBurst (Exs01 光束砲架勢)；
// 這些參數只有 Arisu 的 Controller 有，沒有的 Controller 不設定。
// Wakamo：換彈中 → Reloading (上半身 Normal_Reload)，Q 印記 → ExSkill。
// 移動/衝刺參數由 PlayerMovement 自己設定；這裡只負責以上幾項，讓其他元件不需要知道動畫
[RequireComponent(typeof(Animator))]
[RequireComponent(typeof(PlayerHealth))]
public class PlayerAnimationDriver : MonoBehaviour
{
    [SerializeField, Tooltip("戰鬥流程 (勝利時播勝利動作)，留空時自動抓場景中的")] private BattleFlow battleFlow;

    private static readonly int IsAttackingHash = Animator.StringToHash("IsAttacking");
    private static readonly int IsDeadHash = Animator.StringToHash("IsDead");
    private static readonly int ExSkillHash = Animator.StringToHash("ExSkill");
    private static readonly int VictoryHash = Animator.StringToHash("Victory");
    private static readonly int VolleyHash = Animator.StringToHash("Volley");
    private static readonly int FiresInVolleysHash = Animator.StringToHash("FiresInVolleys");
    private static readonly int BurstLobHash = Animator.StringToHash("BurstLob");
    private static readonly int FullBurstHash = Animator.StringToHash("FullBurst");
    private static readonly int FullBurstStartHash = Animator.StringToHash("FullBurstStart");
    private static readonly int ReloadingHash = Animator.StringToHash("Reloading");

    private Animator animator;
    private PlayerHealth health;
    private PlayerLaser laser;
    private PlayerDroneStrike droneStrike;
    private PlayerArmorForm armorForm;
    private PlayerFullBurst fullBurst;
    private PlayerMagazine magazine;
    private PlayerDetonationMark detonationMark;
    private bool hasController;
    private bool finished;
    // 目前 Controller 有沒有三連射動作 (Volley trigger)、Arisu 的 F / Q 動作；換 Controller 時重新檢查
    private RuntimeAnimatorController checkedController;
    private bool hasVolley;
    private bool hasLob;
    private bool hasFullBurst;
    private bool hasReload;

    private void Awake()
    {
        animator = GetComponent<Animator>();
        health = GetComponent<PlayerHealth>();
        TryGetComponent(out laser);
        TryGetComponent(out droneStrike);
        TryGetComponent(out armorForm);
        TryGetComponent(out fullBurst);
        TryGetComponent(out magazine);
        TryGetComponent(out detonationMark);
        hasController = animator.runtimeAnimatorController != null;
        if (battleFlow == null) battleFlow = FindFirstObjectByType<BattleFlow>();
    }

    private void OnEnable()
    {
        health.OnDied += HandleDied;
        if (droneStrike != null) droneStrike.OnStrikeStarted += HandleStrike;
        if (battleFlow != null) battleFlow.OnVictoryStarted += HandleVictory;
        if (battleFlow != null) battleFlow.OnDefeated += HandleDefeated;
        if (laser != null) laser.OnVolleyStarted += PlayVolley;
        // Toki 裝甲型態的光束砲 = 裝甲 Controller 的 ExSkill (全身動作)
        if (armorForm != null) armorForm.OnCannonStarted += HandleStrike;
        if (fullBurst != null) fullBurst.OnSkillStarted += HandleFullBurst;
        if (detonationMark != null) detonationMark.OnSkillStarted += HandleStrike;
    }

    private void OnDisable()
    {
        health.OnDied -= HandleDied;
        if (droneStrike != null) droneStrike.OnStrikeStarted -= HandleStrike;
        if (battleFlow != null) battleFlow.OnVictoryStarted -= HandleVictory;
        if (battleFlow != null) battleFlow.OnDefeated -= HandleDefeated;
        if (laser != null) laser.OnVolleyStarted -= PlayVolley;
        if (armorForm != null) armorForm.OnCannonStarted -= HandleStrike;
        if (fullBurst != null) fullBurst.OnSkillStarted -= HandleFullBurst;
        if (detonationMark != null) detonationMark.OnSkillStarted -= HandleStrike;
    }

    private void Update()
    {
        if (!hasController || finished) return;
        animator.SetBool(IsAttackingHash, laser != null && laser.IsFiring);
        if (HasVolley()) animator.SetBool(FiresInVolleysHash, laser != null && laser.FiresInVolleys);
        if (hasLob) animator.SetBool(BurstLobHash, laser != null && laser.IsLobbing);
        if (hasFullBurst) animator.SetBool(FullBurstHash, fullBurst != null && fullBurst.IsActive);
        if (hasReload) animator.SetBool(ReloadingHash, magazine != null && magazine.enabled && magazine.IsReloading);
    }

    // Q 全彈發射：上半身從 Exs01 的光束砲架勢開始 (只有 Arisu 的 Controller 有)
    private void HandleFullBurst()
    {
        if (finished || animator.runtimeAnimatorController == null) return;

        HasVolley();
        if (hasFullBurst) animator.SetTrigger(FullBurstStartHash);
    }

    // 三連射每組開始：上半身從頭播一次射擊動作 (只有有 Volley 動作的角色，例如 Toki)
    public void PlayVolley()
    {
        if (finished || animator.runtimeAnimatorController == null || !HasVolley()) return;
        animator.SetTrigger(VolleyHash);
    }

    private bool HasVolley()
    {
        if (checkedController == animator.runtimeAnimatorController) return hasVolley;

        checkedController = animator.runtimeAnimatorController;
        hasVolley = false;
        hasLob = false;
        hasFullBurst = false;
        hasReload = false;
        foreach (AnimatorControllerParameter parameter in animator.parameters)
        {
            if (parameter.nameHash == VolleyHash) hasVolley = true;
            if (parameter.nameHash == BurstLobHash) hasLob = true;
            if (parameter.nameHash == FullBurstHash) hasFullBurst = true;
            if (parameter.nameHash == ReloadingHash) hasReload = true;
        }

        return hasVolley;
    }

    private void HandleStrike()
    {
        if (animator.runtimeAnimatorController != null && !finished) animator.SetTrigger(ExSkillHash);
    }

    // Game Over 會把 timeScale 設為 0，改用不受 timeScale 影響的更新模式，死亡動畫才播得完
    private void HandleDied()
    {
        Finish();
        if (hasController) animator.SetBool(IsDeadHash, true);
    }

    // 撤退落敗 (角色還活著)：同樣播倒地動作。真的死亡時 HandleDied 已經處理過
    private void HandleDefeated()
    {
        if (finished) return;

        HandleDied();
    }

    // 勝利時時間也暫停 (VICTORY 字卡)：同樣改用不受 timeScale 影響的更新模式
    private void HandleVictory()
    {
        Finish();
        if (hasController) animator.SetTrigger(VictoryHash);
    }

    private void Finish()
    {
        finished = true;
        animator.updateMode = AnimatorUpdateMode.UnscaledTime;
        if (hasController) animator.SetBool(IsAttackingHash, false);
    }
}
