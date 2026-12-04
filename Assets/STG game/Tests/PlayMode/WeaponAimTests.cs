using System.Collections;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;

// 開槍時：槍黏在手上 (用握槍姿勢的相對位置，不會因為上下半身動畫不同而脫手)，
// 整個模型繞垂直軸轉到槍管正對射擊方向；停止射擊後慢慢轉回原本的朝向
public class WeaponAimTests
{
    private class StubAim : MonoBehaviour, IAimSource
    {
        public bool aiming;
        public Vector3 direction = Vector3.forward;
        public bool IsAiming => aiming;
        public Vector3 AimDirection => direction;
    }

    private GameObject player;
    private Transform model;
    private Transform hand;
    private Transform weapon;
    private Transform muzzle;
    private StubAim aim;

    [TearDown]
    public void TearDown()
    {
        Object.Destroy(player);
    }

    // 玩家根物件 → 模型 → 手；槍不在手底下 (像 BA 模型一樣掛在根骨)，槍口在槍的前方 1 公尺
    private WeaponAim Create()
    {
        player = new GameObject("Player");
        player.SetActive(false);
        aim = player.AddComponent<StubAim>();
        model = new GameObject("Model").transform;
        model.SetParent(player.transform, false);
        hand = new GameObject("Hand").transform;
        hand.SetParent(model, false);
        hand.localPosition = new Vector3(0.5f, 1f, 0.3f);
        weapon = new GameObject("Weapon").transform;
        weapon.SetParent(model, false);
        weapon.localPosition = hand.localPosition + new Vector3(0f, 0f, 0.1f);
        muzzle = new GameObject("Muzzle").transform;
        muzzle.SetParent(weapon, false);
        muzzle.localPosition = Vector3.forward;

        WeaponAim weaponAim = player.AddComponent<WeaponAim>();
        TestUtil.SetField(weaponAim, "aimSource", aim);
        TestUtil.SetField(weaponAim, "model", model);
        TestUtil.SetField(weaponAim, "hand", hand);
        TestUtil.SetField(weaponAim, "weapon", weapon);
        TestUtil.SetField(weaponAim, "muzzle", muzzle);
        TestUtil.SetField(weaponAim, "turnSpeed", 100000f);
        TestUtil.SetField(weaponAim, "blendSpeed", 100000f);
        player.SetActive(true);
        return weaponAim;
    }

    private float BarrelYawError()
    {
        Vector3 barrel = muzzle.position - weapon.position;
        barrel.y = 0f;
        Vector3 wanted = aim.direction;
        wanted.y = 0f;
        return Vector3.Angle(barrel, wanted);
    }

    [UnityTest]
    public IEnumerator Firing_TurnsTheModelSoTheBarrelPointsAlongTheShot()
    {
        Create();
        aim.aiming = true;
        aim.direction = Vector3.right;
        yield return null;
        yield return null;

        Assert.Less(BarrelYawError(), 1f, "barrel points where the shots go");
    }

    [UnityTest]
    public IEnumerator Firing_KeepsTheWeaponInTheHand_WhenTheHandMovesAway()
    {
        Create();
        aim.aiming = true;
        yield return null;
        Vector3 grip = hand.InverseTransformPoint(weapon.position);

        // 上半身另一個動畫把手移開 (槍本身沒動)：槍要跟著手
        hand.localPosition += new Vector3(0.4f, -0.2f, 0.3f);
        yield return null;

        Assert.Less(Vector3.Distance(grip, hand.InverseTransformPoint(weapon.position)), 0.001f);
    }

    [UnityTest]
    public IEnumerator StopFiring_TurnsTheModelBack()
    {
        WeaponAim weaponAim = Create();
        aim.aiming = true;
        aim.direction = Vector3.right;
        yield return null;
        yield return null;
        Assert.Greater(Quaternion.Angle(model.localRotation, Quaternion.identity), 45f, "turned while firing");

        aim.aiming = false;
        yield return null;
        yield return null;

        Assert.Less(Quaternion.Angle(model.localRotation, Quaternion.identity), 0.5f, "back to the animation's own facing");
    }

    // 跑步動畫的骨盆前傾 (Toki 約 40 度) 疊上射擊的上半身會整個趴下去：射擊時上半身扶正成射擊動畫裡的傾斜，
    // 只修正前後左右的傾斜，不改轉向 (轉向交給上面的模型轉向處理)，腳 (骨盆) 維持跑步動畫
    private Transform pelvis;
    private Transform spine;

    private void AddSpine(WeaponAim weaponAim)
    {
        player.SetActive(false);
        pelvis = new GameObject("Bip001 Pelvis").transform;
        pelvis.SetParent(model, false);
        pelvis.localPosition = Vector3.up * 0.8f;
        spine = new GameObject("Bip001 Spine").transform;
        spine.SetParent(pelvis, false);
        spine.localPosition = Vector3.up * 0.1f;
        hand.SetParent(spine, true);
        TestUtil.SetField(weaponAim, "spine", spine);
        player.SetActive(true);
    }

    // 模擬 Animator：每幀重寫骨盆與脊椎的 local 旋轉 (在 LateUpdate 之前)
    private IEnumerator AnimateFrame(Quaternion pelvisRotation)
    {
        yield return null;
        pelvis.localRotation = pelvisRotation;
        spine.localRotation = Quaternion.identity;
        yield return new WaitForEndOfFrame();
    }

    [UnityTest]
    public IEnumerator Firing_WhileTheLegsLeanForward_KeepsTheUpperBodyUpright()
    {
        WeaponAim weaponAim = Create();
        AddSpine(weaponAim);
        aim.aiming = true;
        Quaternion lean = Quaternion.AngleAxis(45f, Vector3.right);
        yield return AnimateFrame(lean);
        yield return AnimateFrame(lean);

        Assert.Less(Vector3.Angle(spine.up, model.up), 1f, "upper body upright");
        Assert.Less(Quaternion.Angle(pelvis.localRotation, lean), 0.01f, "legs keep running");
    }

    [UnityTest]
    public IEnumerator Firing_DoesNotUntwistTheUpperBody()
    {
        WeaponAim weaponAim = Create();
        AddSpine(weaponAim);
        aim.aiming = true;
        Quaternion twist = Quaternion.AngleAxis(90f, Vector3.up);
        yield return AnimateFrame(twist);
        yield return AnimateFrame(twist);

        Assert.Less(Quaternion.Angle(spine.localRotation, Quaternion.identity), 0.5f, "a pure turn is left to the model yaw");
    }

    [UnityTest]
    public IEnumerator NotFiring_LeavesTheLeanAlone()
    {
        WeaponAim weaponAim = Create();
        AddSpine(weaponAim);
        aim.aiming = false;
        Quaternion lean = Quaternion.AngleAxis(45f, Vector3.right);
        yield return AnimateFrame(lean);

        Assert.Less(Quaternion.Angle(spine.localRotation, Quaternion.identity), 0.01f);
    }
}
