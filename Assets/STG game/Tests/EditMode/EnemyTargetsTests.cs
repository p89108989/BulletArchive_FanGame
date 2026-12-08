using System.Collections.Generic;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;

// 技能找目標：設成「不能被技能指定」的敵人 (Apache) 不會被選到
public class EnemyTargetsTests
{
    [Test]
    public void CollectTargetable_SkipsEnemiesSkillsCannotTarget()
    {
        GameObject normal = new GameObject("Normal", typeof(BoxCollider), typeof(EnemyHealth));
        GameObject hidden = new GameObject("Hidden", typeof(BoxCollider), typeof(EnemyHealth));
        try
        {
            SerializedObject settings = new SerializedObject(hidden.GetComponent<EnemyHealth>());
            settings.FindProperty("skillTargetable").boolValue = false;
            settings.ApplyModifiedPropertiesWithoutUndo();

            List<EnemyHealth> found = new List<EnemyHealth>();
            EnemyTargets.CollectTargetable(found);

            CollectionAssert.Contains(found, normal.GetComponent<EnemyHealth>());
            CollectionAssert.DoesNotContain(found, hidden.GetComponent<EnemyHealth>());
        }
        finally
        {
            Object.DestroyImmediate(normal);
            Object.DestroyImmediate(hidden);
        }
    }
}
