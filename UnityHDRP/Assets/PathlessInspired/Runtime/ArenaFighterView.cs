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
        readonly Transform[] spiderLegs = new Transform[8];
        bool wasAlive = true;
        public Fighter Fighter { get; private set; }
        Material material, skin, dark, light, accent;
        public void Initialize(Fighter fighter, Material body, Material skin, Material dark, Material light, Material accent)
        {
            Fighter = fighter; material = body; this.skin = skin; this.dark = dark; this.light = light; this.accent = accent;
            torso = Joint("Torso", transform, new Vector3(0, .95f, 0));
            Part("Jacket", torso, PrimitiveType.Capsule, Vector3.zero, new Vector3(.68f, .46f, .39f));
            Part("Chest panel", torso, PrimitiveType.Cube, new Vector3(0, .03f, .205f), new Vector3(.46f, .55f, .025f), accent);
            Part("Belt", torso, PrimitiveType.Cube, new Vector3(0, -.35f, 0), new Vector3(.59f, .10f, .39f), dark);
            Part("Buckle", torso, PrimitiveType.Cube, new Vector3(0, -.35f, .208f), new Vector3(.13f, .08f, .025f), light);
            head = Joint("Head", torso, new Vector3(0, .64f, 0));
            Part("Neck", head, PrimitiveType.Cylinder, new Vector3(0, -.2f, 0), new Vector3(.16f, .09f, .16f), skin);
            Part("Face", head, PrimitiveType.Sphere, Vector3.zero, new Vector3(.34f, .42f, .34f), skin);
            Part("Hair", head, PrimitiveType.Sphere, new Vector3(0, .13f, -.025f), new Vector3(.35f, .20f, .34f), dark);
            Part("Left eye", head, PrimitiveType.Sphere, new Vector3(-.07f, .01f, .16f), new Vector3(.035f, .035f, .024f), dark);
            Part("Right eye", head, PrimitiveType.Sphere, new Vector3(.07f, .01f, .16f), new Vector3(.035f, .035f, .024f), dark);
            leftArm = Joint("Left shoulder", torso, new Vector3(-.40f, .27f, 0));
            rightArm = Joint("Right shoulder", torso, new Vector3(.40f, .27f, 0));
            Part("Left sleeve", leftArm, PrimitiveType.Capsule, new Vector3(0, -.25f, 0), new Vector3(.19f, .27f, .19f));
            Part("Right sleeve", rightArm, PrimitiveType.Capsule, new Vector3(0, -.25f, 0), new Vector3(.19f, .27f, .19f));
            Part("Left glove", leftArm, PrimitiveType.Sphere, new Vector3(0, -.52f, 0), new Vector3(.19f, .20f, .19f), dark);
            Part("Right glove", rightArm, PrimitiveType.Sphere, new Vector3(0, -.52f, 0), new Vector3(.19f, .20f, .19f), dark);
            leftLeg = Joint("Left hip", transform, new Vector3(-.17f, .66f, 0));
            rightLeg = Joint("Right hip", transform, new Vector3(.17f, .66f, 0));
            Part("Left trousers", leftLeg, PrimitiveType.Capsule, new Vector3(0, -.27f, 0), new Vector3(.23f, .28f, .23f), dark);
            Part("Right trousers", rightLeg, PrimitiveType.Capsule, new Vector3(0, -.27f, 0), new Vector3(.23f, .28f, .23f), dark);
            Part("Left boot", leftLeg, PrimitiveType.Cube, new Vector3(0, -.57f, .05f), new Vector3(.24f, .17f, .36f), dark);
            Part("Right boot", rightLeg, PrimitiveType.Cube, new Vector3(0, -.57f, .05f), new Vector3(.24f, .17f, .36f), dark);
            if (fighter.DisplayCharacterId == "fog")
                Part("Fog hood", head, PrimitiveType.Sphere, new Vector3(0, .03f, -.10f), new Vector3(.46f, .48f, .30f), material);
            if (fighter.DisplayCharacterId == "mytya")
                Part("Mytishchi badge", torso, PrimitiveType.Sphere, new Vector3(0, .12f, .24f), new Vector3(.18f, .18f, .05f), light);
            if (fighter.DisplayCharacterId == "herman")
                Part("Hero shoulder", torso, PrimitiveType.Sphere, new Vector3(.38f, .32f, 0), new Vector3(.27f, .16f, .3f), light);
            if (fighter.DisplayCharacterId == "spider")
                for (int i = 0; i < 8; i++)
                {
                    var limb = Joint("Spider limb", torso, new Vector3(i < 4 ? -.32f : .32f, -.1f, (i % 4 - 1.5f) * .18f));
                    spiderLegs[i] = limb;
                    limb.localRotation = Quaternion.Euler(0, 0, i < 4 ? 50 : -50);
                    Part("Limb", limb, PrimitiveType.Capsule, new Vector3(0, -.3f, 0), new Vector3(.09f, .36f, .09f));
                }
        }
        static Transform Joint(string name, Transform parent, Vector3 position)
        {
            var go = new GameObject(name); go.transform.SetParent(parent, false); go.transform.localPosition = position; return go.transform;
        }
        void Part(string name, Transform parent, PrimitiveType type, Vector3 position, Vector3 scale, Material overrideMaterial = null)
        {
            var p = GameObject.CreatePrimitive(type); p.name = name; p.transform.SetParent(parent, false); p.transform.localPosition = position; p.transform.localScale = scale;
            p.GetComponent<Renderer>().sharedMaterial = overrideMaterial ? overrideMaterial : material;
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
                if (spiderLegs[i]) spiderLegs[i].localRotation = Quaternion.Euler(Mathf.Sin(step + i * 1.3f) * speed * 20, 0, (i < 4 ? 1 : -1) * (50 + speed * 10 + strike * 15));
        }
    }
}
