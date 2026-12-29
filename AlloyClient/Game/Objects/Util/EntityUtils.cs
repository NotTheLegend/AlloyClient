using System.Collections.Generic;

namespace AlloyClient.Game.Objects.Util;

public static class EntityUtils {

    public static bool FindClosestInteractableInRadius(Vector2 position, float radius, out Entity interactable) {
        interactable = null;

        var closest = float.MaxValue;
        var foundBag = false;

        foreach (var (_, entity) in Map.InteractiveObjects) {
            if (entity == Map.LocalPlayer) {
                continue;
            }
            
            Vector2.DistanceSquared(in position, in entity.Position, out var distance);

            // With the priority on, any bag goes before everything else
            var isBag = Settings.BagPriority && entity.Properties.Loot;
            if (distance <= radius && (isBag == foundBag ? distance < closest : isBag)) {
                closest = distance;
                foundBag = isBag;
                interactable = entity;  
            }
        }

        return interactable != null;
    }
    
    public static Entity FindClosestEntityInRadius(Entity player, IEnumerable<Entity> entities, float radius) {
        Entity closestEntity = null;
        var closestDistance = float.MaxValue;

        foreach (var entity in entities) {
            Vector2.DistanceSquared(player.Position, entity.Position, out var distance);
            
            if (entity == Map.LocalPlayer)
                continue;
            
            if (distance <= radius && distance < closestDistance) {
                closestDistance = distance;
                closestEntity = entity;  
            }
        }
        
        return closestEntity;
    }
    
    public static Entity FindClosestSpecialInRadius(Entity player, IEnumerable<Entity> entities, float radius) {
        Entity closestEntity = null;
        var closestDistance = float.MaxValue;

        foreach (var entity in entities) {
            Vector2.DistanceSquared(player.Position, entity.Position, out var distance);
            
            if (IsCharacter(entity))
                continue;
            
            if (distance <= radius && distance < closestDistance) {
                closestDistance = distance;
                closestEntity = entity;  
            }
        }
        
        return closestEntity;
    }
    
    /// <summary> Doesn't include our player. The time is from the <see cref="PlayerTimeline"/> </summary>
    public static Player GetClosestAlly(Vector2 position, float radius, int time) {
        radius *= radius;
        Player en = null;
        var enDist = float.MaxValue;

        foreach (var (id, entity) in Map.Players) {
            if (entity == Map.LocalPlayer || entity.IsUntouchable)
                continue;

            var dist = Vector2.DistanceSquared(position, entity.GetShownPosition(time));
            
            if (dist > radius || dist >= enDist)
                continue;
            en = entity;
            enDist = dist;
        }

        return en;
    }
    
    public static Entity GetClosestEnemy(Vector2 position, float radius) {
        radius *= radius;
        var entities = Map.Entities.Values;
        Entity en = null;
        var enDist = float.MaxValue;

        foreach (var entity in entities) {
            if (!entity.Properties.IsEnemy || entity.IsUntouchable)
                continue;
            
            Vector2.DistanceSquared(position, entity.Position, out var dist);
            
            if (dist > radius || dist >= enDist)
                continue;
            en = entity;
            enDist = dist;
        }

        return en;
    }

    public static bool IsCharacter(Entity entity) => entity.Properties.IsEnemy || entity.Properties.IsAlly || entity.Properties.IsPlayer || entity.Properties.Class == "Character";
}