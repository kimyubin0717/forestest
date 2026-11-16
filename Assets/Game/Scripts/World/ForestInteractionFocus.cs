using System;
using UnityEngine;

public static class ForestInteractionFocus
{
    public static T Find<T>(ForestGameSession game) where T : Component
    {
        if (game == null || !game.IsPlaying || game.tool == null || game.tool.viewCamera == null) return null;
        var camera = game.tool.viewCamera.transform;
        var hits = Physics.RaycastAll(camera.position, camera.forward, 3.5f, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Collide);
        Array.Sort(hits, (a, b) => a.distance.CompareTo(b.distance));
        foreach (var hit in hits)
        {
            if (game.player != null && hit.transform.IsChildOf(game.player.transform)) continue;
            var target = hit.collider.GetComponentInParent<T>();
            if (target != null) return target;
            if (!hit.collider.isTrigger) break;
        }
        return null;
    }
}
