using UnityEngine;
using UnityEngine.Rendering;

namespace Canyon
{
    [RequireComponent(typeof(CharacterController))]
    public sealed class ExplorerController : MonoBehaviour
    {
        public Transform view;
        public Material trailMaterial;
        CharacterController controller;
        TrailRenderer ribbon, filament;
        ParticleSystem sparks;
        float yaw, pitch = 12, vertical;
        Vector3 cameraVelocity;

        void Start()
        {
            controller = GetComponent<CharacterController>();
            // Keep the camera collision ray from hitting the player itself.
            gameObject.layer = 2;
            yaw = transform.eulerAngles.y;
            Cursor.lockState = CursorLockMode.Locked; Cursor.visible = false;
            ribbon = MakeTrail("Ember ribbon", .7f, .48f, new Vector3(0, .8f, -.2f));
            filament = MakeTrail("Fine light streak", .42f, .11f, new Vector3(.17f, 1f, -.15f));
            var particles = new GameObject("Ember sparks"); particles.transform.SetParent(transform, false); particles.transform.localPosition = new Vector3(0, .65f, -.25f);
            sparks = particles.AddComponent<ParticleSystem>();
            var main = sparks.main; main.loop = true; main.playOnAwake = false; main.simulationSpace = ParticleSystemSimulationSpace.World;
            main.startLifetime = new ParticleSystem.MinMaxCurve(.22f, .58f); main.startSpeed = new ParticleSystem.MinMaxCurve(.5f, 2.2f); main.startSize = new ParticleSystem.MinMaxCurve(.04f, .15f);
            main.startColor = new ParticleSystem.MinMaxGradient(new Color(1, .23f, .03f, .7f), new Color(1, .83f, .25f, .9f)); main.maxParticles = 100;
            var emission = sparks.emission; emission.rateOverTime = 35;
            var shape = sparks.shape; shape.shapeType = ParticleSystemShapeType.Cone; shape.angle = 38; shape.radius = .16f; particles.transform.localRotation = Quaternion.Euler(90, 0, 0);
            var renderer = particles.GetComponent<ParticleSystemRenderer>(); renderer.sharedMaterial = trailMaterial; renderer.renderMode = ParticleSystemRenderMode.Stretch; renderer.lengthScale = 2.5f; renderer.velocityScale = .12f;
            UpdateCamera(true);
        }
        TrailRenderer MakeTrail(string label, float lifetime, float width, Vector3 offset)
        {
            var o = new GameObject(label); o.transform.SetParent(transform, false); o.transform.localPosition = offset;
            var t = o.AddComponent<TrailRenderer>(); t.sharedMaterial = trailMaterial; t.time = lifetime; t.minVertexDistance = .1f; t.widthMultiplier = width;
            t.widthCurve = new AnimationCurve(new Keyframe(0, 1), new Keyframe(.65f, .55f), new Keyframe(1, 0));
            t.colorGradient = new Gradient { colorKeys = new[] { new GradientColorKey(new Color(1, .85f, .35f), 0), new GradientColorKey(new Color(1, .16f, .02f), 1) }, alphaKeys = new[] { new GradientAlphaKey(.9f, 0), new GradientAlphaKey(0, 1) } };
            t.shadowCastingMode = ShadowCastingMode.Off; t.receiveShadows = false; t.emitting = false; return t;
        }
        void Update()
        {
            if (Input.GetKeyDown(KeyCode.Escape)) { Cursor.lockState = CursorLockMode.None; Cursor.visible = true; }
            if (Input.GetMouseButtonDown(0) && Cursor.lockState != CursorLockMode.Locked) { Cursor.lockState = CursorLockMode.Locked; Cursor.visible = false; }
            if (Cursor.lockState == CursorLockMode.Locked)
            {
                yaw += Input.GetAxisRaw("Mouse X") * 2.2f;
                pitch = Mathf.Clamp(pitch - Input.GetAxisRaw("Mouse Y") * 2f, -10, 55);
            }
            Vector2 input = Vector2.ClampMagnitude(new Vector2(Input.GetAxisRaw("Horizontal"), Input.GetAxisRaw("Vertical")), 1);
            Quaternion heading = Quaternion.Euler(0, yaw, 0);
            Vector3 move = heading * new Vector3(input.x, 0, input.y);
            bool sprint = Input.GetKey(KeyCode.LeftShift) && input.sqrMagnitude > .01f;
            if (move.sqrMagnitude > .01f) transform.rotation = Quaternion.Slerp(transform.rotation, Quaternion.LookRotation(move), 1 - Mathf.Exp(-12 * Time.deltaTime));
            vertical = controller.isGrounded ? -2 : vertical - 20 * Time.deltaTime;
            controller.Move((move * (sprint ? 13 : 6) + Vector3.up * vertical) * Time.deltaTime);
            ribbon.emitting = filament.emitting = sprint;
            if (sprint && !sparks.isPlaying) sparks.Play(); else if (!sprint && sparks.isPlaying) sparks.Stop(true, ParticleSystemStopBehavior.StopEmitting);
        }
        void LateUpdate() { if (view) UpdateCamera(false); }
        void UpdateCamera(bool immediate)
        {
            Quaternion rotation = Quaternion.Euler(pitch, yaw, 0);
            Vector3 target = transform.position + Vector3.up * 1.5f;
            Vector3 desired = target + rotation * new Vector3(.9f, .5f, -6.5f);
            Vector3 delta = desired - target;
            if (Physics.SphereCast(target, .22f, delta.normalized, out RaycastHit hit, delta.magnitude, ~(1 << 2), QueryTriggerInteraction.Ignore)) desired = target + delta.normalized * Mathf.Max(.35f, hit.distance - .15f);
            view.position = immediate ? desired : Vector3.SmoothDamp(view.position, desired, ref cameraVelocity, .09f);
            view.rotation = rotation;
        }
        void OnDestroy() { Cursor.lockState = CursorLockMode.None; Cursor.visible = true; }
    }
}
