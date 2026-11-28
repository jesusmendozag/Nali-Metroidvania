using System.Collections;
using Unity.Cinemachine;
using UnityEngine;

// Efectos de "game feel" reutilizables: polvo, chispas, sacudida de cámara y hit-stop.
// Se autoconfigura en cada escena, no requiere objetos previos.
public class GameFX : MonoBehaviour
{
    static GameFX instance;
    ParticleSystem particles;
    ParticleSystem embers;
    CinemachineImpulseSource impulse;
    Coroutine hitStopRoutine;

    static GameFX I
    {
        get
        {
            if (instance == null) { instance = new GameObject("GameFX").AddComponent<GameFX>(); }
            return instance;
        }
    }

    void Awake()
    {
        instance = this;
        particles = BuildParticles("FX_Particles", 0.25f);
        embers = BuildParticles("FX_Embers", -0.01f);
        impulse = gameObject.AddComponent<CinemachineImpulseSource>();
        impulse.ImpulseDefinition.ImpulseDuration = 0.18f;
        impulse.DefaultVelocity = new Vector3(0.4f, -1f, 0f);
        foreach (var cam in FindObjectsByType<CinemachineCamera>(FindObjectsSortMode.None))
        {
            if (cam.GetComponent<CinemachineImpulseListener>() == null) { cam.gameObject.AddComponent<CinemachineImpulseListener>(); }
        }
    }

    ParticleSystem BuildParticles(string name, float gravity)
    {
        var go = new GameObject(name);
        go.transform.SetParent(transform);
        var particles = go.AddComponent<ParticleSystem>();
        particles.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);

        var main = particles.main;
        main.playOnAwake = false;
        main.loop = false;
        main.simulationSpace = ParticleSystemSimulationSpace.World;
        main.startLifetime = new ParticleSystem.MinMaxCurve(0.25f, 0.5f);
        main.startSpeed = new ParticleSystem.MinMaxCurve(2f, 6f);
        main.startSize = new ParticleSystem.MinMaxCurve(0.1f, 0.22f);
        main.gravityModifier = gravity;
        main.maxParticles = 300;

        var emission = particles.emission;
        emission.enabled = false;

        var shape = particles.shape;
        shape.shapeType = ParticleSystemShapeType.Hemisphere;
        shape.radius = 0.2f;
        shape.rotation = new Vector3(-90f, 0f, 0f);

        var size = particles.sizeOverLifetime;
        size.enabled = true;
        size.size = new ParticleSystem.MinMaxCurve(1f, AnimationCurve.Linear(0f, 1f, 1f, 0f));

        var rend = go.GetComponent<ParticleSystemRenderer>();
        Shader shader = Shader.Find("Universal Render Pipeline/2D/Sprite-Unlit-Default");
        if (shader == null) { shader = Shader.Find("Sprites/Default"); }
        rend.material = new Material(shader);
        rend.sortingOrder = 50;
        return particles;
    }

    void EmitAt(Vector2 pos, int count, Color color, float speedMul)
    {
        var p = new ParticleSystem.EmitParams
        {
            position = pos,
            startColor = color,
            applyShapeToPosition = true
        };
        for (int i = 0; i < count; i++)
        {
            Vector2 dir = Random.insideUnitCircle;
            dir.y = Mathf.Abs(dir.y) + 0.2f;
            p.velocity = dir.normalized * Random.Range(2f, 6f) * speedMul;
            particles.Emit(p, 1);
        }
    }

    public static void Dust(Vector2 pos, int count = 8) => I.EmitAt(pos, count, new Color(0.85f, 0.78f, 0.62f, 0.9f), 0.7f);
    public static void Sparks(Vector2 pos, Color color, int count = 12) => I.EmitAt(pos, count, color, 1.4f);

    // Brasa que sube lentamente (fuego de los braseros)
    public static void Ember(Vector2 pos)
    {
        var p = new ParticleSystem.EmitParams
        {
            position = pos + new Vector2(Random.Range(-0.2f, 0.2f), 0f),
            velocity = new Vector2(Random.Range(-0.3f, 0.3f), Random.Range(1.5f, 2.5f)),
            startColor = Random.value > 0.5f ? new Color(1f, 0.75f, 0.3f) : new Color(1f, 0.45f, 0.15f),
            startSize = Random.Range(0.06f, 0.12f),
            startLifetime = Random.Range(0.6f, 1f),
            applyShapeToPosition = false
        };
        I.embers.Emit(p, 1);
    }

    // Partícula brillante sin gravedad (estelas, auras de nahuales)
    public static void Glow(Vector2 pos, Color color, Vector2 velocity, float size, float life)
    {
        var p = new ParticleSystem.EmitParams
        {
            position = pos, velocity = velocity, startColor = color,
            startSize = size, startLifetime = life, applyShapeToPosition = false
        };
        I.embers.Emit(p, 1);
    }

    public static void Shake(float force = 0.5f)
    {
        I.impulse.GenerateImpulseWithForce(force);
    }

    public static void HitStop(float duration = 0.05f)
    {
        if (Time.timeScale == 0f) { return; } // en pausa
        if (I.hitStopRoutine != null) { I.StopCoroutine(I.hitStopRoutine); }
        I.hitStopRoutine = I.StartCoroutine(I.HitStopRoutine(duration));
    }

    IEnumerator HitStopRoutine(float duration)
    {
        Time.timeScale = 0.02f;
        yield return new WaitForSecondsRealtime(duration);
        if (Time.timeScale > 0f) { Time.timeScale = 1f; }
        hitStopRoutine = null;
    }

    void OnDestroy()
    {
        if (instance == this) { instance = null; if (Time.timeScale > 0f) { Time.timeScale = 1f; } }
    }
}
