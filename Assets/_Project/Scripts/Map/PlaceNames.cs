using UnityEngine;

namespace Drawdown
{
    /// <summary>What every place and every road is called, and where it stands on the map.</summary>
    public static class PlaceNames
    {
        /// <summary>On which side of a place its name is written.</summary>
        public enum Side { Above, Below, Left, Right, On }

        public readonly struct Place
        {
            public readonly string Name;
            public readonly Vector2 At;
            public readonly Side Beside;
            /// <summary>Metres from the middle of it to its wall, on the side where the name is.</summary>
            public readonly float Half;
            /// <summary>Only to be read when one looks closer.</summary>
            public readonly bool Close;
            /// <summary>Degrees the writing is turned: for roads.</summary>
            public readonly float Turned;

            public Place(string name, float x, float z, Side beside, float half, bool close = false, float turned = 0f)
            {
                Name = name;
                At = new Vector2(x, z);
                Beside = beside;
                Half = half;
                Close = close;
                Turned = turned;
            }

            public bool IsRoad => Beside == Side.On && Half <= 0f;
        }

        public static readonly Place[] All =
        {
            // The street where Wren lives, down to the water.
            new Place("ADA'S HOUSE", -11.6f, 10f, Side.Left, 6f, true),
            new Place("GARAGE", -9.4f, 18.9f, Side.Left, 4f, true),
            new Place("ARCHIVE", -12f, 29f, Side.Left, 6f, true),
            new Place("HOME", -12.3f, 49f, Side.Left, 7f),
            new Place("BAIT SHOP", -10.9f, 78.3f, Side.Left, 4f, true),
            new Place("THE FARROWS", 11.6f, 15.7f, Side.Right, 6f, true),
            new Place("EMPTY HOUSE", 11.5f, 34.6f, Side.Right, 6f, true),
            new Place("RADIO STATION", 11.9f, 58f, Side.Right, 6f),
            new Place("JETTY", 7f, 104f, Side.Right, 3f, true),

            // Along the county road.
            new Place("FILLING STATION", -31f, -52f, Side.Left, 10f),
            new Place("DINER", 31.5f, -50.6f, Side.Right, 9f),
            new Place("SHERIFF", -85f, -18.5f, Side.Above, 6f),
            new Place("SCHOOL", 98.5f, -18.5f, Side.Above, 11f),
            new Place("TRAILER PARK", -189f, 14f, Side.Left, 5f),
            new Place("PUMP STATION", 189.4f, 100.6f, Side.Right, 8f),
            new Place("HOLT'S CABIN", -115.8f, -72f, Side.Left, 6f),
            new Place("MARSH HOUSE", 104f, -71.8f, Side.Right, 6f),
            new Place("KLINE HOUSE", 212f, -40.6f, Side.Above, 6f),
            new Place("LAKE CABIN", -103.8f, 79.6f, Side.Left, 5f),
            new Place("WATER TOWER", -64f, -108f, Side.Left, 5f),
            new Place("MOTEL", 314f, -66.1f, Side.Below, 13f),
            new Place("GUN CLUB", 292f, 2f, Side.Above, 9f),
            new Place("FAIRGROUND", 446f, 40f, Side.Above, 8f),
            new Place("FERRIS WHEEL", 467f, 23.4f, Side.Right, 5f, true),
            new Place("GHOST TRAIN", 423f, 29.8f, Side.Left, 8f, true),
            new Place("CAROUSEL", 431f, 7f, Side.Left, 6f, true),
            new Place("FARMHOUSE", -526.6f, -117.3f, Side.Above, 6f),
            new Place("BARN", -531f, -158f, Side.Below, 7f),

            // Main Street and round it.
            new Place("HARDWARE", -16.2f, -76.5f, Side.Left, 8f, true),
            new Place("RECORDS", -14.7f, -90f, Side.Left, 7f, true),
            new Place("CINEMA", -21f, -106f, Side.Left, 14f, true),
            new Place("ARCADE", -16.7f, -125f, Side.Left, 8f, true),
            new Place("LAUNDERETTE", -15.3f, -136.5f, Side.Left, 7f, true),
            new Place("WATER AUTHORITY", 16.8f, -80f, Side.Right, 9f, true),
            new Place("DRUGSTORE", 15.1f, -96f, Side.Right, 7f, true),
            new Place("BANK", 14.5f, -111f, Side.Right, 7f, true),
            new Place("HOTEL", 15.9f, -144.6f, Side.Right, 9f, true),
            new Place("THE GREEN", -28f, -190f, Side.Below, 4f, true),
            new Place("CHURCH", -66.2f, -190.5f, Side.Below, 12f),
            new Place("HOSPITAL", 0f, -314.8f, Side.Below, 14f),

            // The woods and the north shore.
            new Place("SAWMILL", -322f, 196f, Side.Above, 20f),
            new Place("CEMETERY", -267.8f, 343.9f, Side.Above, 22f),
            new Place("SUMMER CAMP", 18f, 438f, Side.Above, 6f),
            new Place("CAMP LODGE", 18.1f, 424.3f, Side.Below, 7f, true),
            new Place("CORN", -469f, -152f, Side.On, 6f),

            // What was there before the water.
            new Place("PELL LAKE", -8f, 268f, Side.On, 6f),
            new Place("OLD PELL", 34f, 212f, Side.Right, 0f),
            new Place("CHAPEL", -14f, 201.1f, Side.Above, 9f, true),
            new Place("MERCANTILE", 15.1f, 169.1f, Side.Below, 8f, true),
            new Place("DAM", 160f, 192f, Side.Right, 4f),

            new Place("COUNTY ROAD", -338f, -12f, Side.On, 0f, false, -6f),
            new Place("MAIN STREET", 14f, -222f, Side.On, 0f, false, 90f),
            new Place("RIDGE ROAD", -262f, -246f, Side.On, 0f, false, -23f),
            new Place("NORTH SHORE ROAD", 44f, 356f, Side.On, 0f, false, -2f),
            new Place("LOGGING TRACK", -350f, 300f, Side.On, 0f, false, 60f),
            new Place("DAM ROAD", 192f, 44f, Side.On, 0f, true, 88f),
            new Place("CHAPEL STREET", -92f, -164f, Side.On, 0f, true, 14f),
            new Place("SCHOOL LANE", 92f, -141f, Side.On, 0f, true, 17f),
            new Place("LAKE STREET", 0f, -12f, Side.On, 0f, true, 90f),
        };

        const float OnTheRoad = 2.5f, AtThePlace = 12f, NearTheRoad = 16f;

        /// <summary>What she would say if somebody asked her where she is.</summary>
        public static string Where(Vector3 at)
        {
            Land.Nearest(at.x, at.z, out float away, out _, out Land.Road road);
            float edge = road == null ? 1000f : away - road.Width * 0.5f;
            if (edge < OnTheRoad) return road.Name.ToUpperInvariant();
            if (Mathf.Abs(at.x) < 6f && at.z > -34f && at.z < Land.StreetLength) return "LAKE STREET";
            string nearest = "";
            float best = AtThePlace;
            foreach (Place one in All)
            {
                if (one.Beside == Side.On) continue;
                float to = Vector2.Distance(one.At, new Vector2(at.x, at.z)) - one.Half;
                if (to >= best) continue;
                best = to;
                nearest = one.Name;
            }
            if (nearest != "") return nearest;
            if (edge < NearTheRoad) return road.Name.ToUpperInvariant();
            if (Land.FromCorn(at.x, at.z) < 0f) return "THE CORN";
            return Land.Inshore(at.x, at.z) > 0f ? "THE LAKE" : "THE WOODS";
        }
    }
}
