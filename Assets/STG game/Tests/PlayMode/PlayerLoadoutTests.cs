using System.Collections;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;

// 玩家依選到的角色 (GameSelection) 換裝：只顯示那個角色的模型、換上它的 Animator Controller、
// 只開它自己的技能元件，WeaponAim 改用它的手 / 槍 / 槍口；沒有選角時用第一個角色
public class PlayerLoadoutTests
{
    private GameObject player;
    private GameSelection selection;
    private CharacterProfile rioProfile;
    private CharacterProfile tokiProfile;
    private RuntimeAnimatorController rioController;
    private RuntimeAnimatorController tokiController;

    [TearDown]
    public void TearDown()
    {
        Object.Destroy(player);
        Object.Destroy(selection);
        Object.Destroy(rioProfile);
        Object.Destroy(tokiProfile);
        Object.Destroy(rioController);
        Object.Destroy(tokiController);
    }

    // 記憶體內的空 Controller (不存成資產)
    private static RuntimeAnimatorController CreateController(string name)
    {
        UnityEditor.Animations.AnimatorController controller = new UnityEditor.Animations.AnimatorController { name = name };
        controller.AddLayer("Base Layer");
        return controller;
    }

    private static CharacterProfile CreateProfile(string id, RuntimeAnimatorController controller)
    {
        CharacterProfile profile = ScriptableObject.CreateInstance<CharacterProfile>();
        TestUtil.SetField(profile, "characterId", id);
        TestUtil.SetField(profile, "animatorController", controller);
        return profile;
    }

    // 模型底下放手、槍、槍口 (名字和 BA 模型一樣)
    private static PlayerLoadout.CharacterRig CreateRig(Transform parent, string name, CharacterProfile profile, Behaviour skill)
    {
        GameObject model = new GameObject(name);
        model.transform.SetParent(parent, false);
        Transform hand = new GameObject("Bip001 R Hand").transform;
        hand.SetParent(model.transform, false);
        Transform weapon = new GameObject("Bip001_Weapon").transform;
        weapon.SetParent(model.transform, false);
        Transform muzzle = new GameObject("fire_01").transform;
        muzzle.SetParent(weapon, false);
        muzzle.localPosition = Vector3.forward;

        PlayerLoadout.CharacterRig rig = new PlayerLoadout.CharacterRig();
        TestUtil.SetField(rig, "profile", profile);
        TestUtil.SetField(rig, "model", model);
        TestUtil.SetField(rig, "hand", hand);
        TestUtil.SetField(rig, "weapon", weapon);
        TestUtil.SetField(rig, "muzzle", muzzle);
        TestUtil.SetField(rig, "skills", skill != null ? new[] { skill } : new Behaviour[0]);
        // 例如護盾外皮：複製這個角色的網格，只有選到它時才顯示
        GameObject rim = new GameObject("Rim_" + name);
        rim.transform.SetParent(parent, false);
        TestUtil.SetField(rig, "extraObjects", new[] { rim });
        return rig;
    }

    private PlayerLoadout Create(string selectedId, out PlayerLoadout.CharacterRig rio, out PlayerLoadout.CharacterRig toki, bool withLaser = false)
    {
        rioController = CreateController("Rio");
        tokiController = CreateController("Toki");
        rioProfile = CreateProfile("CH0331", rioController);
        tokiProfile = CreateProfile("CH0187", tokiController);
        selection = ScriptableObject.CreateInstance<GameSelection>();
        if (selectedId != null) selection.Select(selectedId, null, false);

        player = new GameObject("Player");
        player.SetActive(false);
        Animator animator = player.AddComponent<Animator>();
        WeaponAim aim = player.AddComponent<WeaponAim>();
        Behaviour rioSkill = new GameObject("RioSkill").AddComponent<AudioSource>();
        rioSkill.transform.SetParent(player.transform);
        Behaviour tokiSkill = new GameObject("TokiSkill").AddComponent<AudioSource>();
        tokiSkill.transform.SetParent(player.transform);
        rio = CreateRig(player.transform, "CH0331", rioProfile, rioSkill);
        toki = CreateRig(player.transform, "CH0187", tokiProfile, tokiSkill);

        PlayerLoadout loadout = player.AddComponent<PlayerLoadout>();
        TestUtil.SetField(loadout, "gameSelection", selection);
        TestUtil.SetField(loadout, "characters", new[] { rio, toki });
        TestUtil.SetField(loadout, "animator", animator);
        TestUtil.SetField(loadout, "weaponAim", aim);
        if (withLaser)
        {
            PlayerLaser laser = player.AddComponent<PlayerLaser>();
            player.GetComponent<Rigidbody>().useGravity = false;
            TestUtil.SetField(loadout, "laser", laser);
        }

        player.SetActive(true);
        return loadout;
    }

    [UnityTest]
    public IEnumerator SelectedCharacter_ShowsOnlyItsModel_AndUsesItsController()
    {
        PlayerLoadout loadout = Create("CH0187", out PlayerLoadout.CharacterRig rio, out PlayerLoadout.CharacterRig toki);
        yield return null;

        Assert.AreSame(tokiProfile, loadout.Profile);
        Assert.IsTrue(toki.Model.activeSelf, "Toki shown");
        Assert.IsFalse(rio.Model.activeSelf, "Rio hidden");
        Assert.AreSame(tokiController, player.GetComponent<Animator>().runtimeAnimatorController);
    }

    [UnityTest]
    public IEnumerator SelectedCharacter_OnlyEnablesItsOwnSkills()
    {
        Create("CH0187", out PlayerLoadout.CharacterRig rio, out PlayerLoadout.CharacterRig toki);
        yield return null;

        Assert.IsTrue(toki.Skills[0].enabled, "Toki's skill on");
        Assert.IsFalse(rio.Skills[0].enabled, "Rio's drone strike off");
    }

    [UnityTest]
    public IEnumerator SelectedCharacter_OnlyShowsItsOwnExtraObjects()
    {
        Create("CH0187", out PlayerLoadout.CharacterRig rio, out PlayerLoadout.CharacterRig toki);
        yield return null;

        Assert.IsTrue(toki.ExtraObjects[0].activeSelf, "Toki's shield rim");
        Assert.IsFalse(rio.ExtraObjects[0].activeSelf, "Rio's shield rim hidden");
    }

    [UnityTest]
    public IEnumerator SelectedCharacter_AimsWithItsOwnHandAndWeapon()
    {
        Create("CH0187", out PlayerLoadout.CharacterRig rio, out PlayerLoadout.CharacterRig toki);
        yield return null;

        WeaponAim aim = player.GetComponent<WeaponAim>();
        Assert.AreSame(toki.Model.transform, TestUtil.GetField(aim, "model"));
        Assert.AreSame(toki.Hand, TestUtil.GetField(aim, "hand"));
        Assert.AreSame(toki.Weapon, TestUtil.GetField(aim, "weapon"));
        Assert.AreSame(toki.Muzzle, TestUtil.GetField(aim, "muzzle"));
    }

    // 子彈從選到的角色自己的槍口射出
    [UnityTest]
    public IEnumerator SelectedCharacter_ShootsFromItsOwnMuzzle()
    {
        // 測試用的武器沒有光束外觀，Awake 會回報缺欄位；這裡只看槍口有沒有接上
        LogAssert.Expect(LogType.Error, new System.Text.RegularExpressions.Regex("beamPrefab"));
        Create("CH0187", out PlayerLoadout.CharacterRig rio, out PlayerLoadout.CharacterRig toki, true);
        yield return null;

        Assert.AreSame(toki.Muzzle, TestUtil.GetField(player.GetComponent<PlayerLaser>(), "muzzle"));
    }

    [UnityTest]
    public IEnumerator NoSelection_UsesTheFirstCharacter()
    {
        PlayerLoadout loadout = Create(null, out PlayerLoadout.CharacterRig rio, out PlayerLoadout.CharacterRig toki);
        yield return null;

        Assert.AreSame(rioProfile, loadout.Profile);
        Assert.IsTrue(rio.Model.activeSelf);
        Assert.IsFalse(toki.Model.activeSelf);
    }

    [UnityTest]
    public IEnumerator UnknownCharacter_FallsBackToTheFirstCharacter()
    {
        PlayerLoadout loadout = Create("CH0175", out PlayerLoadout.CharacterRig rio, out PlayerLoadout.CharacterRig toki);
        yield return null;

        Assert.AreSame(rioProfile, loadout.Profile, "Wakamo not built yet: play Rio");
        Assert.IsTrue(rio.Model.activeSelf);
    }
}
