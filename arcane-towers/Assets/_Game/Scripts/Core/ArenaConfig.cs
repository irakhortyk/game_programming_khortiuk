// ============================================================
// Клас: ArenaConfig
// Відповідальність: геометрія арени (ScriptableObject): розміри, річка, мости, дороги, координати споруд, зони розміщення.
// Хто викликає / від чого залежить: ArenaBootstrapper, UnitMovement (waypoint-и), CardPlayService (зони), ШІ. DefaultDataCreator створює «насіння».
// Ключові правила GDD: §Р4 — 1 world unit = 1 тайл; арена 18×32; гравець знизу (y < 0); ворог дзеркально по Y.
// ============================================================
using UnityEngine;

namespace ArcaneTowers.Core
{
    [CreateAssetMenu(menuName = "Arcane Towers/Arena Config", fileName = "ArenaConfig")]
    public class ArenaConfig : ScriptableObject
    {
        [Header("Розміри (центр арени — (0; 0))")]
        public float width;                // по X
        public float height;               // по Y

        [Header("Річка і мости")]
        public float riverMinY;
        public float riverMaxY;
        public float bridgeLeftX;
        public float bridgeRightX;

        [Header("Дороги (x дороги)")]
        public float leftLaneX;
        public float rightLaneX;

        [Header("Споруди гравця (ворог — Mirror)")]
        public Vector2 playerLeftTower;
        public Vector2 playerRightTower;
        public Vector2 playerFortress;

        [Header("Зони розміщення гравця (ворог — Mirror)")]
        public Rect playerLeftDeployZone;  // Rect: x, y — лівий нижній кут; width, height
        public Rect playerRightDeployZone;

        [Header("Налагодження")]
        public bool showDebug;

        /// <summary>Половина ширини арени (межа по X).</summary>
        public float HalfWidth => width * 0.5f;

        /// <summary>Половина висоти арени (межа по Y).</summary>
        public float HalfHeight => height * 0.5f;

        /// <summary>Дзеркальна точка для ворога: y → −y.</summary>
        public static Vector2 Mirror(Vector2 point)
        {
            return new Vector2(point.x, -point.y);
        }

        /// <summary>Дзеркальна зона для ворога: та сама ширина, y відбито відносно 0.</summary>
        public static Rect Mirror(Rect zone)
        {
            return new Rect(zone.x, -zone.yMax, zone.width, zone.height);
        }
    }
}
