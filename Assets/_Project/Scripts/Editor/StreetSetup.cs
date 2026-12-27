using System.Linq;
using UnityEngine;

namespace Drawdown.EditorTools
{
    /// <summary>Main Street between the shops: pavements, lamps, meters, benches, and whatever else stands about in a small town. The road runs along z, its middle is x = 0.</summary>
    static class StreetSetup
    {
        const float Kerb = 5f, Fronts = 8.8f, Top = Land.TownLevel + 0.14f;
        const float LampAt = 5.75f;
        static readonly Color Amber = new Color(1f, 0.62f, 0.28f);

        public static void Add(Transform parent)
        {
            var stone = GreyboxStreetBuilder.Mat("Pavement", 0.42f, 0.41f, 0.39f);
            foreach (float side in new[] { -1f, 1f })
                foreach (var (from, to) in new[] { (-204f, -163.6f), (-156.4f, -41f) })
                    GreyboxStreetBuilder.Box("Pavement", GreyboxStreetBuilder.plots, new Vector3(side * (Kerb + Fronts) * 0.5f, Top - 0.4f, (from + to) * 0.5f), new Vector3(Fronts - Kerb, 0.8f, to - from), stone);
            var park = Land.Plot.Named("Car park");
            GreyboxStreetBuilder.Box("Car park", GreyboxStreetBuilder.plots, new Vector3(park.Centre.x, Top - 0.45f, park.Centre.y), new Vector3(park.Half.y * 2f, 0.8f, park.Half.x * 2f - 0.4f), GreyboxStreetBuilder.Mat("Forecourt", 0.4f, 0.39f, 0.37f));

            var things = GreyboxStreetBuilder.Group("Main Street", parent);
            for (int i = 0; i < 9; i++)
            {
                float z = -52f - i * 19f, side = i % 2 == 0 ? -1f : 1f;
                if (z < -156f && z > -164f) z = -168f;
                StreetLamp(things, new Vector3(side * LampAt, Top, z), side < 0f ? 90f : -90f, i == 5);
            }
            for (int i = 0; i < 4; i++) // on to the hospital
            {
                float side = i % 2 == 0 ? 1f : -1f, z = -214f - i * 20f;
                StreetLamp(things, PlacesSetup.Ground(side * (Kerb + 1.2f), z), side < 0f ? 90f : -90f, i == 2);
            }

            Vector3 Kerbside(float side, float z, float from = 5.55f) => new Vector3(side * from, Top, z);
            void Thin(string model, float side, float z, float from = 5.55f) => PlacesSetup.GivesWay(PellLakeArt.Place(model, things, Kerbside(side, z, from), side * -90f));
            for (int i = 0; i < 9; i++) Thin("ParkingMeter", -1f, -73.5f - i * 6.5f);
            for (int i = 0; i < 6; i++) Thin("ParkingMeter", 1f, -74f - i * 6.5f);
            foreach (var (name, side, z, from, yaw) in new[]
            {
                ("Hydrant", -1f, -68.6f, 5.6f, 90f), ("Hydrant", 1f, -118.8f, 5.6f, -90f), ("Hydrant", -1f, -166.5f, 5.6f, 90f),
                ("TrashCan", -1f, -84f, 8.3f, 12f), ("TrashCan", 1f, -101.6f, 8.3f, 40f), ("TrashCan", -1f, -117.4f, 9.6f, 0f), ("TrashCan", -1f, -116.6f, 10.6f, 64f), ("TrashCan", 1f, -153.4f, 8f, 20f),
                ("Bench", -1f, -97.2f, 8.1f, 90f), ("Bench", 1f, -92.5f, 8.1f, -90f), ("Bench", 1f, -111f, 8.0f, -90f), ("Bench", -1f, -143.6f, 7.9f, 90f),
                ("Crate", -1f, -118.1f, 13.2f, 24f), ("Crate", -1f, -116.2f, 15f, 70f), ("Carton", -1f, -117.8f, 14.4f, 50f), ("MeterBox", -1f, -115.35f, 17f, 0f)
            }) PlacesSetup.Thing(name, things, Kerbside(side, z, from), yaw);
            Thin("NewsBox", -1f, -81.6f, 8.2f);
            Thin("NewsBox", 1f, -89.2f, 8.2f);
            Thin("NewsBox", 1f, -89.8f, 8.2f);
            PellLakeArt.Place("PhoneBox", things, Kerbside(-1f, -145.8f, 7.6f), 90f);
            GreyboxStreetBuilder.PointLight(things, "Phone box light", Kerbside(-1f, -145.8f, 7.6f) + Vector3.up * 2.1f, new Color(1f, 0.86f, 0.64f), 2.4f, 4.5f).gameObject.AddComponent<BadContact>();
            foreach (var (x, z, yaw) in new[] { (15f, -125f, 92f), (22.5f, -133f, 84f) }) PlacesSetup.Thing("CoveredCar", things, new Vector3(x, Top - 0.05f, z), yaw);
            StreetLamp(things, new Vector3(27f, Top - 0.05f, -128.5f), -90f, true);

            // The light at the crossing only blinks.
            PlacesSetup.Stand("TrafficLight", "Traffic light", Kerbside(1f, -155.2f, 5.8f), 0f, Surface.Road, 220f);
            PlacesSetup.Stand("TrafficLight", "Traffic light", Kerbside(-1f, -164.8f, 5.8f), 180f, Surface.Road, 220f);

            // The green, and the angel they put there for the hundred and fourteen.
            var green = Land.Plot.Named("Green");
            foreach (float angle in new[] { 45f, 135f, 225f, 315f })
            {
                Vector3 at = Quaternion.Euler(0f, angle, 0f) * Vector3.forward * 8.4f;
                PlacesSetup.Thing("Bench", things, PlacesSetup.Ground(green.Centre.x + at.x, green.Centre.y + at.z), angle + 180f);
            }
            PlacesSetup.Thing("GothicStatue", things, PlacesSetup.Ground(green.Centre.x + 11.8f, green.Centre.y), 90f, 1.15f);
            PlacesSetup.Asleep(things.gameObject, 130f);
        }

        static void StreetLamp(Transform parent, Vector3 at, float yaw, bool bad)
        {
            var post = PlacesSetup.Thing("TownLamp", parent, at, yaw);
            var solid = post.GetComponent<BoxCollider>();
            solid.size = new Vector3(0.2f, solid.size.y, 0.2f);
            var bulb = GameObject.CreatePrimitive(PrimitiveType.Sphere);
            Object.DestroyImmediate(bulb.GetComponent<Collider>());
            bulb.name = "Bulb";
            bulb.transform.SetParent(post, false);
            bulb.transform.localPosition = Vector3.up * BulbAt;
            bulb.transform.localScale = new Vector3(0.15f, 0.22f, 0.15f);
            bulb.GetComponent<MeshRenderer>().sharedMaterial = PellLakeArt.Paint("Glow", Town.PellLake);
            var lamp = GreyboxStreetBuilder.PointLight(parent, "Lamp light", at + Vector3.up * BulbAt, Amber, 20f, 14f);
            if (bad) lamp.gameObject.AddComponent<BadContact>();
            PlacesSetup.GivesWay(post.gameObject, bulb, lamp.gameObject);
        }

        const float BulbAt = 3.95f;
    }
}
