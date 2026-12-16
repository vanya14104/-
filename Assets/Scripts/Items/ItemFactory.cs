using UnityEngine;

namespace TruckCamper
{
    /// <summary>Создаёт вид и физические объекты предметов из ItemDefinition (без префабов).</summary>
    public static class ItemFactory
    {
        /// <summary>Добавляет к parent визуал предмета (без коллайдеров).</summary>
        public static GameObject BuildVisual(ItemDefinition def, Transform parent)
        {
            var root = new GameObject("Visual");
            root.transform.SetParent(parent, false);
            MakeMesh(def.shape, def.size, def.cylinderAlongZ, def.color, root.transform, Vector3.zero);
            if (def.hasAccent)
                MakeMesh(ItemShape.Box, def.accentSize, false, def.accentColor, root.transform, def.accentPosition);
            return root;
        }

        public static GameObject MakeMesh(ItemShape shape, Vector3 size, bool alongZ, Color color, Transform parent, Vector3 localPos)
        {
            var type = shape == ItemShape.Box ? PrimitiveType.Cube : shape == ItemShape.Cylinder ? PrimitiveType.Cylinder : PrimitiveType.Sphere;
            var go = GameObject.CreatePrimitive(type);
            Object.Destroy(go.GetComponent<Collider>());
            go.transform.SetParent(parent, false);
            go.transform.localPosition = localPos;
            if (shape == ItemShape.Cylinder)
            {
                // Цилиндр Unity: высота 2, ось Y
                if (alongZ)
                {
                    go.transform.localRotation = Quaternion.Euler(90f, 0f, 0f);
                    go.transform.localScale = new Vector3(size.x, size.z * 0.5f, size.y);
                }
                else go.transform.localScale = new Vector3(size.x, size.y * 0.5f, size.z);
            }
            else go.transform.localScale = size;
            go.GetComponent<Renderer>().sharedMaterial = MaterialLibrary.Get(color);
            return go;
        }

        /// <summary>Физический предмет в мире.</summary>
        public static WorldItem Create(ItemDefinition def, int count, Vector3 position, Quaternion rotation)
        {
            var go = new GameObject("Item_" + def.displayName);
            go.transform.SetPositionAndRotation(position, rotation);

            var box = go.AddComponent<BoxCollider>();
            box.size = def.size;
            if (def.hasAccent)
            {
                // Расширяем коллайдер, чтобы охватить вторую деталь
                var b = new Bounds(Vector3.zero, def.size);
                b.Encapsulate(new Bounds(def.accentPosition, def.accentSize));
                box.center = b.center;
                box.size = b.size;
            }
            if (GameBootstrap.Settings != null) box.sharedMaterial = GameBootstrap.Settings.itemPhysics;

            var rb = go.AddComponent<Rigidbody>();
            rb.mass = def.mass;
            rb.interpolation = RigidbodyInterpolation.Interpolate;
            rb.collisionDetectionMode = CollisionDetectionMode.ContinuousDynamic;
            rb.sleepThreshold = 0.05f;

            BuildVisual(def, go.transform);

            var item = go.AddComponent<WorldItem>();
            item.Init(def, Mathf.Max(1, count));
            return item;
        }
    }
}
