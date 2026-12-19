using System;
using UnityEditor;
using UnityEngine;

public static class SetProjectileTargetLayers
{
    public static string Run()
    {
        SetTargetLayer("Assets/Prefabs/Player Character.prefab", "Enemy");
        SetTargetLayer("Assets/Prefabs/Enemy.prefab", "Player");
        return "Configured player projectiles to target Enemy and enemy projectiles to target Player.";
    }

    private static void SetTargetLayer(string prefabPath, string targetLayerName)
    {
        int targetLayer = LayerMask.NameToLayer(targetLayerName);
        if (targetLayer < 0)
        {
            throw new InvalidOperationException($"Layer '{targetLayerName}' is not defined.");
        }

        GameObject prefab = PrefabUtility.LoadPrefabContents(prefabPath);
        if (!prefab)
        {
            throw new InvalidOperationException($"Could not load {prefabPath}.");
        }

        try
        {
            Shooter shooter = prefab.GetComponent<Shooter>();
            if (!shooter)
            {
                throw new InvalidOperationException($"No Shooter component found in {prefabPath}.");
            }

            var serializedShooter = new SerializedObject(shooter);
            SerializedProperty targetLayers = serializedShooter.FindProperty("projectileTargetLayers");
            if (targetLayers == null || targetLayers.propertyType != SerializedPropertyType.LayerMask)
            {
                throw new InvalidOperationException($"Shooter in {prefabPath} has no projectile target mask field.");
            }

            targetLayers.intValue = 1 << targetLayer;
            serializedShooter.ApplyModifiedPropertiesWithoutUndo();

            if (!PrefabUtility.SaveAsPrefabAsset(prefab, prefabPath))
            {
                throw new InvalidOperationException($"Could not save {prefabPath}.");
            }
        }
        finally
        {
            PrefabUtility.UnloadPrefabContents(prefab);
        }
    }
}
