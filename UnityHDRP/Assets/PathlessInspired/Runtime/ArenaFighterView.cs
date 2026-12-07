using UnityEngine;
using MellstroynostGame.Game;

namespace Canyon
{
    /// <summary>Lightweight articulated pose controller; simulation remains authoritative.</summary>
    public sealed class ArenaFighterView : MonoBehaviour
    {
        Transform torso, head, leftArm, rightArm, leftLeg, rightLeg;
        float step, action, hurt, death;
        AbilitySlot actionSlot;
        readonly Transform[] spiderLegs = new Transform[6];
        bool wasAlive = true;
        public Fighter Fighter { get; private set; }
        Material material;
        public void Initialize(Fighter fighter, Material body)
        {
            Fighter = fighter; material = body;
            torso = Joint("Torso", transform, new Vector3(0, .95f, 0));
            Part("Jacket", torso, PrimitiveType.Capsule, Vector3.zero, new Vector3(.7f, .52f, .43f));
            head = Joint("Head", torso, new Vector3(0, .65f, 0));
            Part("Head", head, PrimitiveType.Sphere, Vector3.zero, Vector3.one * .38f);
            leftArm = Joint("Left shoulder", torso, new Vector3(-.42f, .32f, 0));
            rightArm = Joint("Right shoulder", torso, new Vector3(.42f, .32f, 0));
            Part("Left arm", leftArm, PrimitiveType.Capsule, new Vector3(0, -.3f, 0), new Vector3(.21f, .31f, .21f));
            Part("Right arm", rightArm, PrimitiveType.Capsule, new Vector3(0, -.3f, 0), new Vector3(.21f, .31f, .21f));
            leftLeg = Joint("Left hip", transform, new Vector3(-.19f, .66f, 0));
            rightLeg = Joint("Right hip", transform, new Vector3(.19f, .66f, 0));
            Part("Left leg", leftLeg, PrimitiveType.Capsule, new Vector3(0, -.33f, 0), new Vector3(.25f, .34f, .25f));
            Part("Right leg", rightLeg, PrimitiveType.Capsule, new Vector3(0, -.33f, 0), new Vector3(.25f, .34f, .25f));
            if (fighter.DisplayCharacterId == "spider")
                for (int i = 0; i < 6; i++)
                {
                    var limb = Joint("Spider limb", torso, new Vector3(i < 3 ? -.32f : .32f, -.1f, (i % 3 - 1) * .2f));
                    spiderLegs[i] = limb;
                    limb.localRotation = Quaternion.Euler(0, 0, i < 3 ? 50 : -50);
                    Part("Limb", limb, PrimitiveType.Capsule, new Vector3(0, -.3f, 0), new Vector3(.09f, .36f, .09f));
                }
        }
        static Transform Joint(string name, Transform parent, Vector3 position)
        {
            var go = new GameObject(name); go.transform.SetParent(parent, false); go.transform.localPosition = position; return go.transform;
        }
        void Part(string name, Transform parent, PrimitiveType type, Vector3 position, Vector3 scale)
        {
            var p = GameObject.CreatePrimitive(type); p.name = name; p.transform.SetParent(parent, false); p.transform.localPosition = position; p.transform.localScale = scale;
            p.GetComponent<Renderer>().sharedMaterial = material;
            var col = p.GetComponent<Collider>(); if (col) Destroy(col);
        }
        public void Attack(AbilitySlot slot = AbilitySlot.Primary) { actionSlot = slot; action = 1; }
        public void Hit() { hurt = 1; }
        void Update()
        {
            if (Fighter == null) return;
            float speed = Mathf.Clamp01(Fighter.Velocity.Length() / Mathf.Max(1, Fighter.BaseSpeed));
            step += Time.deltaTime * Mathf.Lerp(3f, 10f, speed);
            action = Mathf.MoveTowards(action, 0, Time.deltaTime * 3.6f);
            hurt = Mathf.MoveTowards(hurt, 0, Time.deltaTime * 3f);
            if (!Fighter.IsAlive) { if (wasAlive) death = 0; death = Mathf.MoveTowards(death, 1, Time.deltaTime * 1.7f); }
            wasAlive = Fighter.IsAlive;
            float stride = Mathf.Sin(step) * speed;
            float strike = Mathf.Sin((1 - action) * Mathf.PI) * (action > 0 ? 1 : 0);
            float burst = actionSlot == AbilitySlot.Ultimate ? strike : 0;
            float dashLean = actionSlot == AbilitySlot.Secondary || actionSlot == AbilitySlot.Ability ? strike * 18 : 0;
            torso.localRotation = Quaternion.Euler(6 * speed + dashLean + hurt * -12 + death * 78, strike * 12, stride * 4);
            torso.localPosition = new Vector3(0, .95f + Mathf.Abs(stride) * .07f + Mathf.Sin(Time.time * 2) * .015f, 0);
            leftLeg.localRotation = Quaternion.Euler(stride * 34, 0, 0);
            rightLeg.localRotation = Quaternion.Euler(-stride * 34, 0, 0);
            leftArm.localRotation = Quaternion.Euler(-stride * 26 - strike * 25 - burst * 100, 0, 8 + burst * 28);
            rightArm.localRotation = Quaternion.Euler(stride * 26 - strike * 115, 0, -8 - strike * 25);
            head.localRotation = Quaternion.Euler(-death * 15 - burst * 10, 0, -stride * 4);
            for (int i = 0; i < spiderLegs.Length; i++)
                if (spiderLegs[i]) spiderLegs[i].localRotation = Quaternion.Euler(Mathf.Sin(step + i * 1.3f) * speed * 20, 0, (i < 3 ? 1 : -1) * (50 + speed * 10 + strike * 15));
        }
    }
}
