using UnityEngine;

// Motas de polvo / esporas flotando alrededor de la cámara para dar atmósfera a la cueva.
public class AmbientMotes : MonoBehaviour
{
    [SerializeField] Color color = new Color(0.8f, 1f, 0.85f, 0.5f);
    [SerializeField] float rate = 12f;

    void Start()
    {
        var go = new GameObject("Motes");
        go.transform.SetParent(transform, false);
        go.transform.localPosition = new Vector3(0f, 0f, 10f);
        var ps = go.AddComponent<ParticleSystem>();
        ps.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);

        var main = ps.main;
        main.loop = true;
        main.startLifetime = new ParticleSystem.MinMaxCurve(5f, 9f);
        main.startSpeed = new ParticleSystem.MinMaxCurve(0.1f, 0.5f);
        main.startSize = new ParticleSystem.MinMaxCurve(0.06f, 0.14f);
        main.startColor = color;
        main.simulationSpace = ParticleSystemSimulationSpace.World;
        main.maxParticles = 150;

        var emission = ps.emission;
        emission.rateOverTime = rate;

        var shape = ps.shape;
        shape.shapeType = ParticleSystemShapeType.Box;
        shape.scale = new Vector3(34f, 20f, 1f);

        var noise = ps.noise;
        noise.enabled = true;
        noise.strength = 0.4f;
        noise.frequency = 0.2f;

        var fade = ps.colorOverLifetime;
        fade.enabled = true;
        var g = new Gradient();
        g.SetKeys(new[] { new GradientColorKey(Color.white, 0f), new GradientColorKey(Color.white, 1f) },
                  new[] { new GradientAlphaKey(0f, 0f), new GradientAlphaKey(1f, 0.3f), new GradientAlphaKey(1f, 0.7f), new GradientAlphaKey(0f, 1f) });
        fade.color = g;

        var rend = go.GetComponent<ParticleSystemRenderer>();
        Shader shader = Shader.Find("Universal Render Pipeline/2D/Sprite-Unlit-Default");
        if (shader == null) { shader = Shader.Find("Sprites/Default"); }
        rend.material = new Material(shader);
        rend.sortingOrder = 40;

        ps.Simulate(6f, true, true);
        ps.Play();
    }
}
