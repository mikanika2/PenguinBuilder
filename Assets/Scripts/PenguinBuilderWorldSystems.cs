using System;
using UnityEngine;

namespace PenguinBuilder
{
    [Serializable]
    public sealed class BuilderContract
    {
        public string title;
        public string client;
        public string building;
        public int reward;
        public int minimumLevel;
    }

    public sealed class ContractBoard : MonoBehaviour
    {
        public BuilderContract[] Contracts { get; private set; }
        public BuilderContract ActiveContract { get; private set; }
        private int nextContract;

        public void Initialize(BuilderSave save)
        {
            Contracts = new[]
            {
                new BuilderContract { title = "Домик для Пипа", client = "Пип, пингвин", building = "Небольшой деревянный дом", reward = 420, minimumLevel = 1 },
                new BuilderContract { title = "Ледяное убежище", client = "Нука, тюлень", building = "Уютный ледяной дом", reward = 560, minimumLevel = 1 },
                new BuilderContract { title = "Дом для семьи", client = "Кай и семья", building = "Семейный коттедж", reward = 850, minimumLevel = 2 },
                new BuilderContract { title = "Гостевой дом", client = "Фрост, песец", building = "Гостевой домик", reward = 1250, minimumLevel = 3 },
                new BuilderContract { title = "Мастерская у порта", client = "Бьёрн, морж", building = "Небольшая мастерская", reward = 1800, minimumLevel = 4 }
            };
            nextContract = Mathf.Clamp(save.contractIndex, 0, Contracts.Length);
            if (!string.IsNullOrEmpty(save.activeContractTitle))
            {
                foreach (var contract in Contracts)
                    if (contract.title == save.activeContractTitle) ActiveContract = contract;
            }
        }

        public BuilderContract GetNextAvailable(int playerLevel)
        {
            if (ActiveContract != null || Contracts == null) return null;
            for (int i = nextContract; i < Contracts.Length; i++)
                if (Contracts[i].minimumLevel <= playerLevel) return Contracts[i];
            return null;
        }

        public bool AcceptNext(BuilderSave save)
        {
            BuilderContract contract = GetNextAvailable(save.level);
            if (contract == null) return false;
            ActiveContract = contract;
            save.activeContractTitle = contract.title;
            save.activeContractReward = contract.reward;
            save.contractIndex = Array.IndexOf(Contracts, contract) + 1;
            return true;
        }

        public int CompleteActive(BuilderSave save)
        {
            if (ActiveContract == null) return 0;
            int reward = ActiveContract.reward;
            ActiveContract = null;
            save.activeContractTitle = "";
            save.activeContractReward = 0;
            return reward;
        }
    }

    public sealed class ArcticWorldSystems : MonoBehaviour
    {
        private Light sun;
        private float dayTime;

        private void MakeVisualOnly(GameObject visual)
        {
            Collider hitbox = visual.GetComponent<Collider>();
            if (hitbox != null) hitbox.enabled = false;
        }

        public void Generate()
        {
            var sunObject = new GameObject("ArcticDayNightSun");
            sun = sunObject.AddComponent<Light>();
            sun.type = LightType.Directional;
            sun.shadows = LightShadows.Soft;
            sun.intensity = 1.15f;

            for (int i = 0; i < 12; i++)
            {
                float angle = i * Mathf.PI * 2f / 12f;
                Vector3 p = new Vector3(Mathf.Cos(angle) * 17f, 0, Mathf.Sin(angle) * 17f);
                CreateIceRock(p, UnityEngine.Random.Range(0.7f, 1.8f));
            }

            CreatePine(new Vector3(-12, 0, 2));
            CreatePine(new Vector3(-14, 0, 5));
            CreatePine(new Vector3(12, 0, -7));
            CreateIgloo(new Vector3(12, 0, 10));
            CreateIgloo(new Vector3(15, 0, 7));

            CreateAnimal("SealClient", new Vector3(8, 0, -5), new Color(0.45f, 0.55f, 0.62f), true);
            CreateAnimal("FoxClient", new Vector3(-10, 0, -4), new Color(0.9f, 0.55f, 0.25f), false);
            CreateAnimal("PenguinResident", new Vector3(10, 0, 2), new Color(0.08f, 0.1f, 0.14f), false);
        }

        private void Update()
        {
            if (sun == null) return;
            dayTime += Time.deltaTime * 0.015f;
            float angle = (dayTime % 1f) * 360f;
            sun.transform.rotation = Quaternion.Euler(angle - 25f, 35f, 0);
            float daylight = Mathf.Clamp01(Mathf.Sin((angle - 90f) * Mathf.Deg2Rad) * 0.5f + 0.5f);
            sun.intensity = Mathf.Lerp(0.18f, 1.2f, daylight);
            sun.color = Color.Lerp(new Color(0.42f, 0.52f, 0.78f), new Color(1f, 0.91f, 0.78f), daylight);
        }

        private void CreateIceRock(Vector3 position, float scale)
        {
            GameObject rock = GameObject.CreatePrimitive(PrimitiveType.Sphere);
            rock.name = "ArcticIceRock";
            rock.transform.position = position + Vector3.up * (scale * 0.28f);
            rock.transform.localScale = new Vector3(scale, scale * 0.65f, scale * 0.8f);
            rock.GetComponent<Renderer>().material.color = new Color(0.66f, 0.82f, 0.91f);
            MakeVisualOnly(rock);
        }

        private void CreatePine(Vector3 position)
        {
            GameObject trunk = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            trunk.name = "SnowPineTrunk";
            trunk.transform.position = position + Vector3.up * 0.8f;
            trunk.transform.localScale = new Vector3(0.22f, 0.8f, 0.22f);
            trunk.GetComponent<Renderer>().material.color = new Color(0.35f, 0.25f, 0.18f);
            MakeVisualOnly(trunk);
            for (int i = 0; i < 3; i++)
            {
                GameObject crown = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
                crown.name = "SnowPineCrown";
                crown.transform.position = position + Vector3.up * (1.2f + i * 0.65f);
                crown.transform.localScale = new Vector3(1.5f - i * 0.28f, 1.2f, 1.5f - i * 0.28f);
                crown.GetComponent<Renderer>().material.color = new Color(0.82f, 0.91f, 0.96f);
                MakeVisualOnly(crown);
            }
        }

        private void CreateIgloo(Vector3 position)
        {
            GameObject dome = GameObject.CreatePrimitive(PrimitiveType.Sphere);
            dome.name = "VillageIgloo";
            dome.transform.position = position + Vector3.up * 0.55f;
            dome.transform.localScale = new Vector3(2.4f, 1.2f, 2.1f);
            dome.GetComponent<Renderer>().material.color = new Color(0.72f, 0.87f, 0.94f);
            MakeVisualOnly(dome);
            GameObject door = GameObject.CreatePrimitive(PrimitiveType.Cube);
            door.name = "IglooEntrance";
            door.transform.position = position + new Vector3(0, 0.35f, 1.02f);
            door.transform.localScale = new Vector3(0.65f, 0.7f, 0.12f);
            door.GetComponent<Renderer>().material.color = new Color(0.18f, 0.28f, 0.38f);
            MakeVisualOnly(door);
        }

        private void CreateAnimal(string objectName, Vector3 position, Color bodyColor, bool seal)
        {
            GameObject root = new GameObject(objectName);
            root.transform.position = position;
            GameObject body = GameObject.CreatePrimitive(PrimitiveType.Capsule);
            body.transform.SetParent(root.transform, false);
            body.transform.localPosition = Vector3.up * (seal ? 0.42f : 0.72f);
            body.transform.localScale = seal ? new Vector3(0.8f, 0.55f, 1.15f) : new Vector3(0.65f, 0.85f, 0.55f);
            body.GetComponent<Renderer>().material.color = bodyColor;
            MakeVisualOnly(body);
            GameObject head = GameObject.CreatePrimitive(PrimitiveType.Sphere);
            head.transform.SetParent(root.transform, false);
            head.transform.localPosition = new Vector3(0, seal ? 0.65f : 1.45f, 0.25f);
            head.transform.localScale = Vector3.one * 0.48f;
            head.GetComponent<Renderer>().material.color = bodyColor;
            MakeVisualOnly(head);
            if (!seal)
            {
                GameObject belly = GameObject.CreatePrimitive(PrimitiveType.Sphere);
                belly.transform.SetParent(root.transform, false);
                belly.transform.localPosition = new Vector3(0, 0.72f, 0.27f);
                belly.transform.localScale = new Vector3(0.42f, 0.62f, 0.16f);
                belly.GetComponent<Renderer>().material.color = Color.white;
                MakeVisualOnly(belly);
            }
        }
    }
}
