using System.Collections.Generic;
using System.Runtime.InteropServices;
using Alloy.UiLib.Core;

namespace AlloyClient.Utils;

public static class Extensions {
    
    extension(Random random) {
        public int NextRange(int max) => random.Next(max + 1);
        
        public int NextRange(int min, int max) => random.Next(min, max + 1);
        
        public float PlusMinus(float range) => random.NextSingle() * range * 2 - range;

        public float NextSingle(float min, float max) => min + random.NextSingle() * (max - min);
    }
    
    extension(DisplayObject sprite) {
        public DisplayObject GetTypeFromList(Type[] list) {
            var obj = sprite;
            var len = list.Length;

            while (obj != null) {
                for (var i = 0; i < len; i++) {
                    if (obj.GetType() == list[i])
                        return obj;
                }

                obj = obj.Parent;
            }
        
            return null;
        }
    }

    extension<T>(List<T> collection) {
        public ReadOnlySpan<T> AsReadOnlySpan() => CollectionsMarshal.AsSpan(collection);
    }
}