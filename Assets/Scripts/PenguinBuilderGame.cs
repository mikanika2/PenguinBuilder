using System;
using System.Collections.Generic;
using UnityEngine;

namespace PenguinBuilder
{
    public enum BuildMaterial { Wood, Stone, Ice }
    public enum BuilderTool { Hammer, Shovel, Saw }

    [Serializable]
    public sealed class BuilderSave
    {
        public int coins = 500;
        public int xp;
        public int level = 1;
        public int wood = 20;
        public int stone = 10;
        public int ice = 10;
        public int hammerLevel = 1;
        public int shovelLevel = 1;
        public int sawLevel = 1;
        public int stage;
        public int contractIndex;
        public string activeContractTitle = "";
        public int activeContractReward;
        public int workers;
    }

    public sealed class PenguinBuilderGame : MonoBehaviour
    {
        private const string SaveKey = "penguin_builder_save_v1";
        private BuilderSave save;
        private Transform penguin;
        private Transform cameraPivot;
        private CharacterController controller;
        private ContractBoard contractBoard;
        private float cameraYaw = 35f;
        private float cameraPitch = 22f;
        private float cameraDistance = 7f;
        private Vector2 moveInput;
        private Vector2 lookInput;
        private bool draggingLook;
        private Vector2 leftTouchOrigin;
        private Vector2 rightTouchLast;
        private bool leftTouchActive;
        private float workerProductionTimer;
        private string notice = "Добро пожаловать! Построй свой первый дом.";
        private float noticeUntil;
        private readonly List<GameObject> houseParts = new List<GameObject>();
        private GUIStyle titleStyle, textStyle, buttonStyle, panelStyle;
        private bool stylesReady;

        private int[] stageCosts = { 4, 6, 3, 4, 3 };
        private string[] stageNames = { "Фундамент", "Стены", "Окна и дверь", "Крыша", "Отделка" };

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        private static void AutoStart()
        {
            if (FindObjectOfType<PenguinBuilderGame>() != null) return;
            new GameObject("PenguinBuilderRuntime").AddComponent<PenguinBuilderGame>();
        }

        private void Awake()
        {
            Application.targetFrameRate = 60;
            Screen.sleepTimeout = SleepTimeout.NeverSleep;
            QualitySettings.vSyncCount = 0;
            Load();
            CreateWorld();
            var worldSystems = gameObject.AddComponent<ArcticWorldSystems>();
            worldSystems.Generate();
            contractBoard = gameObject.AddComponent<ContractBoard>();
            contractBoard.Initialize(save);
            CreatePenguin();
            CreateCamera();
            UpdateHouseVisuals();
        }

        private void Update()
        {
            ReadInput();
            MovePenguin();
            UpdateCamera();
            UpdateWorkerProduction();
        }

        private void Load()
        {
            if (PlayerPrefs.HasKey(SaveKey))
            {
                try { save = JsonUtility.FromJson<BuilderSave>(PlayerPrefs.GetString(SaveKey)); }
                catch { save = new BuilderSave(); }
            }
            if (save == null) save = new BuilderSave();
            save.stage = Mathf.Clamp(save.stage, 0, stageNames.Length);
            save.workers = Mathf.Clamp(save.workers, 0, 5);
            save.coins = Mathf.Max(0, save.coins);
        }

        private void Save()
        {
            PlayerPrefs.SetString(SaveKey, JsonUtility.ToJson(save));
            PlayerPrefs.Save();
        }

        private Material MakeMaterial(Color color)
        {
            Shader shader = Shader.Find("Standard");
            if (shader == null) shader = Shader.Find("Universal Render Pipeline/Lit");
            var mat = new Material(shader);
            mat.color = color;
            return mat;
        }

        private GameObject Primitive(PrimitiveType type, string objectName, Vector3 position, Vector3 scale, Color color, Transform parent = null)
        {
            GameObject go = GameObject.CreatePrimitive(type);
            go.name = objectName;
            go.transform.position = position;
            go.transform.localScale = scale;
            if (parent != null) go.transform.SetParent(parent, true);
            var renderer = go.GetComponent<Renderer>();
            if (renderer != null) renderer.material = MakeMaterial(color);
            return go;
        }

        private void CreateWorld()
        {
            Primitive(PrimitiveType.Plane, "Snowfield", Vector3.zero, new Vector3(12, 1, 12), new Color(0.82f, 0.91f, 0.98f));
            Primitive(PrimitiveType.Cube, "Workshop", new Vector3(-7, 1, 5), new Vector3(4, 2, 3), new Color(0.42f, 0.55f, 0.66f));
            Primitive(PrimitiveType.Cube, "MaterialsDepot", new Vector3(7, 0.8f, 5), new Vector3(3, 1.6f, 3), new Color(0.65f, 0.48f, 0.3f));
            Primitive(PrimitiveType.Sphere, "SnowHill", new Vector3(-9, 0.2f, -8), new Vector3(7, 1.2f, 5), Color.white);
            RenderSettings.ambientLight = new Color(0.65f, 0.72f, 0.82f);
            RenderSettings.fog = true;
            RenderSettings.fogColor = new Color(0.78f, 0.88f, 0.96f);
            RenderSettings.fogMode = FogMode.Linear;
            RenderSettings.fogStartDistance = 25;
            RenderSettings.fogEndDistance = 75;
        }

        private void CreatePenguin()
        {
            var root = new GameObject("PenguinHero");
            root.transform.position = new Vector3(0, 0.05f, -2);
            penguin = root.transform;
            controller = root.AddComponent<CharacterController>();
            controller.height = 1.8f;
            controller.radius = 0.42f;
            controller.center = new Vector3(0, 0.9f, 0);
            PenguinPart(PrimitiveType.Capsule, "PenguinBody", root.transform.position + Vector3.up * 0.9f,
                new Vector3(0.85f, 1, 0.75f), new Color(0.08f, 0.1f, 0.14f), root.transform);
            PenguinPart(PrimitiveType.Sphere, "WhiteBelly", root.transform.position + new Vector3(0, 0.85f, 0.32f),
                new Vector3(0.58f, 0.72f, 0.18f), Color.white, root.transform);
            PenguinPart(PrimitiveType.Sphere, "Head", root.transform.position + new Vector3(0, 1.65f, 0),
                new Vector3(0.72f, 0.62f, 0.68f), new Color(0.08f, 0.1f, 0.14f), root.transform);
            PenguinPart(PrimitiveType.Cube, "Beak", root.transform.position + new Vector3(0, 1.55f, 0.38f),
                new Vector3(0.22f, 0.12f, 0.25f), new Color(1f, 0.48f, 0.05f), root.transform);
            PenguinPart(PrimitiveType.Cube, "HardHat", root.transform.position + new Vector3(0, 1.98f, 0),
                new Vector3(0.82f, 0.16f, 0.72f), new Color(1f, 0.65f, 0.05f), root.transform);
            PenguinPart(PrimitiveType.Cube, "LeftFoot", root.transform.position + new Vector3(-0.22f, 0.12f, 0.15f),
                new Vector3(0.28f, 0.12f, 0.42f), new Color(1f, 0.42f, 0.02f), root.transform);
            PenguinPart(PrimitiveType.Cube, "RightFoot", root.transform.position + new Vector3(0.22f, 0.12f, 0.15f),
                new Vector3(0.28f, 0.12f, 0.42f), new Color(1f, 0.42f, 0.02f), root.transform);
        }

        private void PenguinPart(PrimitiveType type, string objectName, Vector3 position, Vector3 scale, Color color, Transform parent)
        {
            GameObject part = Primitive(type, objectName, position, scale, color, parent);
            Collider visualCollider = part.GetComponent<Collider>();
            if (visualCollider != null) visualCollider.enabled = false;
        }

        private void CreateCamera()
        {
            var cameraGo = new GameObject("Main Camera");
            cameraGo.tag = "MainCamera";
            var cam = cameraGo.AddComponent<Camera>();
            cam.fieldOfView = 60;
            cameraPivot = new GameObject("CameraPivot").transform;
            cameraPivot.position = penguin.position + Vector3.up * 1.35f;
            cameraGo.transform.SetParent(cameraPivot, false);
            cameraGo.transform.localPosition = new Vector3(0, 0, -cameraDistance);
            cameraGo.transform.localRotation = Quaternion.identity;
            cameraPivot.rotation = Quaternion.Euler(cameraPitch, cameraYaw, 0);
            cameraGo.AddComponent<AudioListener>();
        }

        private void ReadInput()
        {
            moveInput = Vector2.zero;
            if (Input.GetKey(KeyCode.W) || Input.GetKey(KeyCode.UpArrow)) moveInput.y += 1;
            if (Input.GetKey(KeyCode.S) || Input.GetKey(KeyCode.DownArrow)) moveInput.y -= 1;
            if (Input.GetKey(KeyCode.A) || Input.GetKey(KeyCode.LeftArrow)) moveInput.x -= 1;
            if (Input.GetKey(KeyCode.D) || Input.GetKey(KeyCode.RightArrow)) moveInput.x += 1;
            if (Input.touchCount > 0)
            {
                for (int i = 0; i < Input.touchCount; i++)
                {
                    Touch t = Input.GetTouch(i);
                    Vector2 p = t.position;
                    if (p.x < Screen.width * 0.45f)
                    {
                        if (t.phase == TouchPhase.Began) { leftTouchOrigin = p; leftTouchActive = true; }
                        if (t.phase == TouchPhase.Moved || t.phase == TouchPhase.Stationary)
                        {
                            Vector2 delta = p - leftTouchOrigin;
                            moveInput = Vector2.ClampMagnitude(delta / 65f, 1f);
                        }
                        if (t.phase == TouchPhase.Ended || t.phase == TouchPhase.Canceled) leftTouchActive = false;
                    }
                    else
                    {
                        if (t.phase == TouchPhase.Began) { rightTouchLast = p; draggingLook = true; }
                        if (t.phase == TouchPhase.Moved && draggingLook)
                        {
                            Vector2 delta = p - rightTouchLast;
                            cameraYaw += delta.x * 0.18f;
                            cameraPitch = Mathf.Clamp(cameraPitch - delta.y * 0.12f, 8, 55);
                            rightTouchLast = p;
                        }
                        if (t.phase == TouchPhase.Ended || t.phase == TouchPhase.Canceled) draggingLook = false;
                    }
                }
            }
            if (Input.GetMouseButtonDown(1)) rightTouchLast = Input.mousePosition;
            if (Input.GetMouseButton(1))
            {
                Vector2 p = Input.mousePosition;
                Vector2 delta = p - rightTouchLast;
                cameraYaw += delta.x * 0.18f;
                cameraPitch = Mathf.Clamp(cameraPitch - delta.y * 0.12f, 8, 55);
                rightTouchLast = p;
            }
        }

        private void MovePenguin()
        {
            if (controller == null) return;
            Vector3 forward = Quaternion.Euler(0, cameraYaw, 0) * Vector3.forward;
            Vector3 right = Quaternion.Euler(0, cameraYaw, 0) * Vector3.right;
            Vector3 direction = Vector3.ClampMagnitude(forward * moveInput.y + right * moveInput.x, 1f);
            controller.SimpleMove(direction * 4.2f);
            if (direction.sqrMagnitude > 0.01f) penguin.rotation = Quaternion.Slerp(penguin.rotation, Quaternion.LookRotation(direction), Time.deltaTime * 10);
        }

        private void UpdateCamera()
        {
            if (cameraPivot == null) return;
            cameraPivot.position = penguin.position + Vector3.up * 1.35f;
            cameraPivot.rotation = Quaternion.Euler(cameraPitch, cameraYaw, 0);
        }

        private void UpdateHouseVisuals()
        {
            foreach (var part in houseParts) if (part != null) Destroy(part);
            houseParts.Clear();
            Vector3 c = new Vector3(4, 0, 3);
            if (save.stage >= 1) AddPart(Primitive(PrimitiveType.Cube, "Foundation", c + new Vector3(0, 0.12f, 0), new Vector3(3.2f, 0.24f, 2.8f), new Color(0.55f, 0.58f, 0.62f)));
            if (save.stage >= 2)
            {
                AddPart(Primitive(PrimitiveType.Cube, "BackWall", c + new Vector3(0, 1.25f, -1.2f), new Vector3(3.2f, 2.3f, 0.2f), new Color(0.55f, 0.32f, 0.16f)));
                AddPart(Primitive(PrimitiveType.Cube, "LeftWall", c + new Vector3(-1.5f, 1.25f, 0), new Vector3(0.2f, 2.3f, 2.6f), new Color(0.62f, 0.38f, 0.2f)));
                AddPart(Primitive(PrimitiveType.Cube, "RightWall", c + new Vector3(1.5f, 1.25f, 0), new Vector3(0.2f, 2.3f, 2.6f), new Color(0.62f, 0.38f, 0.2f)));
                AddPart(Primitive(PrimitiveType.Cube, "FrontWall", c + new Vector3(0, 1.25f, 1.2f), new Vector3(3.2f, 2.3f, 0.2f), new Color(0.55f, 0.32f, 0.16f)));
            }
            if (save.stage >= 3)
            {
                AddPart(Primitive(PrimitiveType.Cube, "Door", c + new Vector3(0, 0.8f, 1.31f), new Vector3(0.65f, 1.6f, 0.08f), new Color(0.28f, 0.16f, 0.1f)));
                AddPart(Primitive(PrimitiveType.Cube, "Window", c + new Vector3(-0.9f, 1.45f, 1.32f), new Vector3(0.55f, 0.55f, 0.08f), new Color(0.35f, 0.75f, 0.95f)));
            }
            if (save.stage >= 4)
                AddPart(Primitive(PrimitiveType.Cube, "Roof", c + new Vector3(0, 2.55f, 0), new Vector3(3.6f, 0.25f, 3f), new Color(0.3f, 0.18f, 0.12f)));
            if (save.stage >= 5)
                AddPart(Primitive(PrimitiveType.Cube, "RoofTrim", c + new Vector3(0, 2.72f, 0), new Vector3(3.8f, 0.1f, 3.2f), new Color(0.16f, 0.12f, 0.1f)));
        }

        private void AddPart(GameObject part) { houseParts.Add(part); }

        private void AwardXp(int amount)
        {
            save.xp += Mathf.Max(0, amount);
            while (save.xp >= save.level * 100)
            {
                save.xp -= save.level * 100;
                save.level++;
                save.coins += 100;
                ShowNotice("Новый уровень " + save.level + "! +100 монет.");
            }
        }

        private void UpdateWorkerProduction()
        {
            if (save.workers <= 0) return;
            workerProductionTimer += Time.deltaTime;
            if (workerProductionTimer < 45f) return;
            workerProductionTimer -= 45f;
            save.wood += save.workers;
            save.stone += Mathf.Max(1, save.workers / 2);
            Save();
            ShowNotice("Рабочие добыли материалы: +" + save.workers + " дерева.");
        }

        private void HireWorker()
        {
            if (save.workers >= 5) { ShowNotice("В бригаде уже максимум 5 рабочих."); return; }
            int cost = 250 + save.workers * 350;
            if (save.coins < cost) { ShowNotice("Для найма нужно " + cost + " монет."); return; }
            save.coins -= cost;
            save.workers++;
            Save();
            ShowNotice("Рабочий нанят! Теперь в бригаде: " + save.workers + ".");
        }

        private void Work()
        {
            if (save.stage >= stageNames.Length) { ShowNotice("Дом готов! Его можно продать."); return; }
            int cost = stageCosts[save.stage];
            bool needsStone = save.stage == 0;
            int available = needsStone ? save.stone : save.wood;
            if (available < cost)
            {
                ShowNotice(needsStone ? "Не хватает камня. Купи материалы." : "Не хватает дерева. Купи материалы.");
                return;
            }
            if (needsStone) save.stone -= cost; else save.wood -= cost;
            int toolLevel = save.stage == 0 ? save.shovelLevel :
                            (save.stage == 2 || save.stage == 4 ? save.sawLevel : save.hammerLevel);
            save.stage++;
            AwardXp(30 + toolLevel * 5 + save.workers * 5);
            if (Time.time >= noticeUntil) ShowNotice("Этап завершён: " + stageNames[save.stage - 1]);
            Save();
            UpdateHouseVisuals();
        }

        private void BuyMaterials()
        {
            if (save.coins < 120) { ShowNotice("Нужно 120 монет."); return; }
            save.coins -= 120; save.wood += 15; save.stone += 10; save.ice += 10;
            Save(); ShowNotice("Материалы куплены.");
        }

        private void UpgradeHammer() { UpgradeTool(BuilderTool.Hammer); }

        private void UpgradeTool(BuilderTool tool)
        {
            int current = tool == BuilderTool.Hammer ? save.hammerLevel :
                          tool == BuilderTool.Shovel ? save.shovelLevel : save.sawLevel;
            if (current >= 5) { ShowNotice("Этот инструмент уже максимального уровня."); return; }
            int cost = current * 200;
            if (save.coins < cost) { ShowNotice("Не хватает монет для улучшения."); return; }
            save.coins -= cost;
            if (tool == BuilderTool.Hammer) save.hammerLevel++;
            else if (tool == BuilderTool.Shovel) save.shovelLevel++;
            else save.sawLevel++;
            Save();
            ShowNotice(tool + " улучшен до уровня " + (current + 1) + ".");
        }

        private void AcceptContract()
        {
            if (contractBoard == null) return;
            if (contractBoard.AcceptNext(save))
            {
                Save();
                ShowNotice("Заказ принят: " + save.activeContractTitle);
            }
            else if (!string.IsNullOrEmpty(save.activeContractTitle))
                ShowNotice("Сначала заверши текущий заказ.");
            else
                ShowNotice("Пока нет доступных заказов. Повышай уровень.");
        }

        private void SellHouse()
        {
            if (save.stage < stageNames.Length) { ShowNotice("Сначала дострой дом."); return; }
            int price = 650 + save.hammerLevel * 35 + save.level * 25 + save.workers * 60;
            int contractReward = contractBoard != null ? contractBoard.CompleteActive(save) : 0;
            save.coins += price + contractReward;
            AwardXp(100 + save.workers * 10);
            save.stage = 0;
            Save();
            UpdateHouseVisuals();
            string extra = contractReward > 0 ? " Включая награду за заказ: " + contractReward + " монет." : "";
            ShowNotice("Дом продан за " + price + " монет!" + extra);
        }

        private void ShowNotice(string message) { notice = message; noticeUntil = Time.time + 4f; }

        private void InitStyles()
        {
            if (stylesReady) return;
            titleStyle = new GUIStyle(GUI.skin.label) { fontSize = Mathf.Clamp(Screen.width / 28, 20, 34), fontStyle = FontStyle.Bold, normal = { textColor = Color.white } };
            textStyle = new GUIStyle(GUI.skin.label) { fontSize = Mathf.Clamp(Screen.width / 48, 14, 22), normal = { textColor = Color.white } };
            buttonStyle = new GUIStyle(GUI.skin.button) { fontSize = Mathf.Clamp(Screen.width / 55, 13, 20), fixedHeight = Mathf.Clamp(Screen.height * 0.065f, 42, 66), wordWrap = true };
            panelStyle = new GUIStyle(GUI.skin.box) { normal = { background = Texture2D.grayTexture } };
            stylesReady = true;
        }

        private void OnGUI()
        {
            InitStyles();
            float pad = 14;
            GUI.Box(new Rect(pad, pad, Mathf.Min(Screen.width - 2 * pad, 520), 138), GUIContent.none, panelStyle);
            GUI.Label(new Rect(pad + 12, pad + 8, 490, 35), "PENGUIN BUILDER", titleStyle);
            GUI.Label(new Rect(pad + 12, pad + 47, 490, 54),
                "Монеты: " + save.coins + "   Ур. " + save.level + "   XP: " + save.xp + "\nДерево: " + save.wood + "  Камень: " + save.stone + "  Лёд: " + save.ice + "  Рабочие: " + save.workers, textStyle);

            float w = Mathf.Min(220, Screen.width * 0.43f);
            float h = Mathf.Clamp(Screen.height * 0.07f, 44, 66);
            float x = Screen.width - w - pad;
            float y = Screen.height - pad - h;
            if (GUI.Button(new Rect(x, y, w, h), save.stage >= 5 ? "Дом построен" : "Работать: " + (save.stage < 5 ? stageNames[save.stage] : ""), buttonStyle)) Work();
            y -= h + 8;
            if (GUI.Button(new Rect(x, y, w, h), "Купить материалы (120)", buttonStyle)) BuyMaterials();
            y -= h + 8;
            if (GUI.Button(new Rect(x, y, w, h), "Молоток ур. " + save.hammerLevel + " — улучшить", buttonStyle)) UpgradeTool(BuilderTool.Hammer);
            y -= h + 8;
            if (GUI.Button(new Rect(x, y, w, h), "Лопата ур. " + save.shovelLevel + " — улучшить", buttonStyle)) UpgradeTool(BuilderTool.Shovel);
            y -= h + 8;
            if (GUI.Button(new Rect(x, y, w, h), "Пила ур. " + save.sawLevel + " — улучшить", buttonStyle)) UpgradeTool(BuilderTool.Saw);
            y -= h + 8;
            if (GUI.Button(new Rect(x, y, w, h), "Принять заказ", buttonStyle)) AcceptContract();
            y -= h + 8;
            if (GUI.Button(new Rect(x, y, w, h), "Продать дом / сдать заказ", buttonStyle)) SellHouse();
            y -= h + 8;
            int hireCost = 250 + save.workers * 350;
            if (GUI.Button(new Rect(x, y, w, h), save.workers >= 5 ? "Бригада заполнена" : "Нанять рабочего (" + hireCost + ")", buttonStyle)) HireWorker();

            GUI.Label(new Rect(pad, Screen.height - 100, Screen.width * 0.55f, 85),
                "Слева: касание/перетаскивание — движение\nСправа: свайп — камера. На ПК: WASD + правая кнопка мыши.",
                textStyle);
            if (Time.time < noticeUntil)
            {
                float nw = Mathf.Min(Screen.width - 30, 520);
                GUI.Box(new Rect((Screen.width - nw) / 2, 130, nw, 62), notice, panelStyle);
            }
        }
    }
}
