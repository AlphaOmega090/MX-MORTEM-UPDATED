// MX Mortem - Mimic-inspired chase dressing. A dark service doorway with two burning eyes,
// under strobing red alarm lights. Spawned inside the cinema root, so it vanishes with the shot.
using UnityEngine;

namespace MXMortem
{
    public class ChaseAlarm : MonoBehaviour
    {
        Light[] lamps;
        float phase;

        public static ChaseAlarm Create(Transform parent, Vector3 center, float ceil, Vector3 look)
        {
            if (parent == null) return null;
            var go = new GameObject("ChaseAlarm");
            go.transform.SetParent(parent, false);
            var alarm = go.AddComponent<ChaseAlarm>();
            alarm.Build(center, ceil, look);
            return alarm;
        }

        void Build(Vector3 c, float ceil, Vector3 look)
        {
            Vector3 side = Vector3.Cross(Vector3.up, look);
            if (side.sqrMagnitude < 0.01f) side = Vector3.right;
            side.Normalize();
            Vector3 door = c + look * 4.6f;

            var frame = MX.Mat(new Color(0.09f, 0.09f, 0.11f), 0.35f, 0f, 0.55f);
            var glow = MX.Mat(new Color(1f, 0.07f, 0.05f), 0.35f, 3.2f);
            var plate = MX.Mat(new Color(0.16f, 0.02f, 0.02f), 0.5f, 0.5f);

            // a recessed doorway: jambs, lintel and a dark inner panel
            MX.Prim(PrimitiveType.Cube, transform, door - side * 1.15f + Vector3.up * 1.55f, new Vector3(0.34f, 3.1f, 0.42f), frame);
            MX.Prim(PrimitiveType.Cube, transform, door + side * 1.15f + Vector3.up * 1.55f, new Vector3(0.34f, 3.1f, 0.42f), frame);
            MX.Prim(PrimitiveType.Cube, transform, door + Vector3.up * 3.15f, new Vector3(2.6f, 0.3f, 0.42f), frame);
            MX.Prim(PrimitiveType.Cube, transform, door - look * 0.18f + Vector3.up * 1.5f, new Vector3(2.0f, 3.0f, 0.08f), plate);

            // the thin endoskeleton silhouette, waiting in the gap: two huge eyes and a wire-thin torso
            var torso = MX.Prim(PrimitiveType.Cube, transform, door - look * 0.26f + Vector3.up * 1.2f, new Vector3(0.34f, 2.3f, 0.16f), frame);
            torso.transform.rotation = Quaternion.LookRotation(-look);
            var eyeL = MX.Prim(PrimitiveType.Cube, transform, door - look * 0.3f - side * 0.26f + Vector3.up * 2.12f, new Vector3(0.22f, 0.13f, 0.07f), glow);
            var eyeR = MX.Prim(PrimitiveType.Cube, transform, door - look * 0.3f + side * 0.26f + Vector3.up * 2.12f, new Vector3(0.22f, 0.13f, 0.07f), glow);
            eyeL.transform.rotation = eyeR.transform.rotation = Quaternion.LookRotation(-look);
            var halo = new GameObject("eye_halo").AddComponent<Light>();
            halo.transform.SetParent(transform, false);
            halo.transform.position = door - look * 0.5f + Vector3.up * 2.1f;
            halo.type = LightType.Point; halo.range = 3.4f; halo.color = new Color(1f, 0.1f, 0.13f);
            halo.intensity = 2.1f; halo.shadows = LightShadows.None;

            // ceiling alarm strobes wash the whole chase tile in red
            lamps = new Light[3];
            Vector3[] offsets = { Vector3.zero, look * 4f, -look * 3.5f };
            for (int i = 0; i < lamps.Length; i++)
            {
                var lg = new GameObject("alarm_" + i).AddComponent<Light>();
                lg.transform.SetParent(transform, false);
                lg.transform.position = c + offsets[i] + Vector3.up * (ceil - 0.25f);
                lg.type = LightType.Point; lg.range = 7.5f;
                lg.color = new Color(1f, 0.12f, 0.09f); lg.intensity = 0.2f;
                lg.shadows = LightShadows.None;
                lamps[i] = lg;
                MX.Prim(PrimitiveType.Cube, transform, lg.transform.position, new Vector3(0.42f, 0.12f, 0.42f), glow);
            }
        }

        void Update()
        {
            if (lamps == null) return;
            phase += Time.deltaTime;
            float p = Mathf.PingPong(phase * 1.6f, 1f);
            float on = Mathf.SmoothStep(0.28f, 0.42f, p) * (1f - Mathf.SmoothStep(0.92f, 1f, p));
            for (int i = 0; i < lamps.Length; i++)
                if (lamps[i] != null) lamps[i].intensity = Mathf.Lerp(0.18f, 2.8f, on);
        }
    }
}
