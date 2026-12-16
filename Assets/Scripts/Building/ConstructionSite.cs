using System.Collections.Generic;
using System.Text;
using UnityEngine;

namespace TruckCamper
{
    /// <summary>Стройплощадка модуля: принимает детали (E), стадии закрываются инструментом (ЛКМ),
    /// разбирается молотком/ключом (ПКМ) в обратном порядке. Готовый модуль даёт эффекты.</summary>
    public class ConstructionSite : InteractableBehaviour, IToolTarget
    {
        public static readonly List<ConstructionSite> All = new List<ConstructionSite>();

        public BlueprintDefinition Def { get; private set; }
        public TruckGrid Grid { get; private set; }
        public Vector2Int Origin { get; private set; }
        public bool Rotated { get; private set; }
        public int Stage { get; set; }
        public int[] Installed { get; private set; } = new int[0];
        public bool Enabled { get; set; }
        public ModuleStatus Status { get; set; } = ModuleStatus.Idle;

        public bool IsComplete => Stage >= Def.stages.Length;
        private BlueprintStage Current => Def.stages[Stage];

        private GameObject[][] pieceObjects;
        private StagePiece[][] pieceData;
        private Renderer indicator;
        private Light lamp;
        private float workTimer, disTimer, lastWork, lastDis;

        // ---------- Создание ----------

        public static ConstructionSite Create(BlueprintDefinition def, TruckGrid grid, Vector2Int origin, bool rotated)
        {
            var go = new GameObject("Site_" + def.displayName);
            go.transform.SetParent(grid.Origin, false);
            var size = TruckGrid.Footprint(def, rotated);
            go.transform.localPosition = grid.FootprintLocalCenter(origin, size);
            go.transform.localRotation = rotated ? Quaternion.Euler(0f, 90f, 0f) : Quaternion.identity;

            var site = go.AddComponent<ConstructionSite>();
            site.Setup(def, grid, origin, rotated);
            return site;
        }

        private void Setup(BlueprintDefinition def, TruckGrid grid, Vector2Int origin, bool rotated)
        {
            Def = def;
            Grid = grid;
            Origin = origin;
            Rotated = rotated;
            Enabled = def.startsEnabled;
            grid.Register(this);

            float cell = grid.CellSize;
            // Рамка в нерасёрнутом виде: X — поперёк кузова (y клеток), Z — вдоль (x клеток)
            var box = gameObject.AddComponent<BoxCollider>();
            box.isTrigger = true;
            box.size = new Vector3(def.size.y * cell, def.colliderHeight, def.size.x * cell);
            box.center = new Vector3(0f, def.colliderHeight * 0.5f, 0f);

            BuildPieces();
            BuildIndicator(def.colliderHeight);
            ResetInstalled();
            RefreshVisuals();
        }

        private void BuildPieces()
        {
            int n = Def.stages.Length;
            pieceObjects = new GameObject[n][];
            pieceData = new StagePiece[n][];
            for (int s = 0; s < n; s++)
            {
                var pieces = Def.stages[s].pieces;
                pieceObjects[s] = new GameObject[pieces.Length];
                pieceData[s] = pieces;
                for (int i = 0; i < pieces.Length; i++)
                {
                    var p = pieces[i];
                    var pivot = new GameObject($"Piece_{s}_{i}");
                    pivot.transform.SetParent(transform, false);
                    pivot.transform.localPosition = p.position;
                    pivot.transform.localRotation = Quaternion.Euler(p.euler);
                    var mesh = ItemFactory.MakeMesh(p.shape, p.scale, false, p.color, pivot.transform, Vector3.zero);
                    mesh.name = "Mesh";
                    pivot.SetActive(false);
                    pivot.AddComponent<Pop>();
                    pieceObjects[s][i] = pivot;
                }
            }
        }

        private void BuildIndicator(float height)
        {
            if (Def.toggleable)
            {
                var ind = GameObject.CreatePrimitive(PrimitiveType.Sphere);
                Destroy(ind.GetComponent<Collider>());
                ind.name = "Indicator";
                ind.transform.SetParent(transform, false);
                ind.transform.localPosition = new Vector3(0f, Mathf.Min(height, 1.0f) + 0.08f, 0f);
                ind.transform.localScale = Vector3.one * 0.07f;
                indicator = ind.GetComponent<Renderer>();
                ind.SetActive(false);
            }
            if (Def.emitsLight)
            {
                var l = new GameObject("Lamp");
                l.transform.SetParent(transform, false);
                l.transform.localPosition = new Vector3(0f, 1.65f, 0f);
                lamp = l.AddComponent<Light>();
                lamp.type = LightType.Point;
                lamp.range = 6f;
                lamp.intensity = 1.6f;
                lamp.color = new Color(1f, 0.92f, 0.75f);
                lamp.enabled = false;
            }
        }

        private void ResetInstalled()
        {
            Installed = IsComplete ? new int[0] : new int[Current.requirements.Length];
        }

        private void OnEnable() => All.Add(this);

        private void OnDisable() => All.Remove(this);

        private void OnDestroy()
        {
            if (Grid != null) Grid.Unregister(this);
        }

        // ---------- Состояние стадий ----------

        private bool AllInstalled
        {
            get
            {
                if (IsComplete) return false;
                var reqs = Current.requirements;
                for (int i = 0; i < reqs.Length; i++)
                    if (Installed[i] < reqs[i].count) return false;
                return true;
            }
        }

        private bool AnyInstalled
        {
            get
            {
                foreach (int i in Installed) if (i > 0) return true;
                return false;
            }
        }

        /// <summary>Установить состояние (загрузка сохранения).</summary>
        public void Restore(int stage, int[] installed, bool enabled)
        {
            Stage = Mathf.Clamp(stage, 0, Def.stages.Length);
            ResetInstalled();
            for (int i = 0; i < Installed.Length && installed != null && i < installed.Length; i++) Installed[i] = installed[i];
            Enabled = enabled;
            RefreshVisuals();
        }

        private void CompleteStage()
        {
            Stage++;
            ResetInstalled();
            RefreshVisuals();
            WarningCenter.Instance?.Toast(IsComplete ? $"{Def.displayName}: готово!" : $"Этап завершён. Дальше: {Current.name}");
        }

        private void RefreshVisuals()
        {
            for (int s = 0; s < pieceObjects.Length; s++)
            {
                var objs = pieceObjects[s];
                int reveal = 0;
                bool dim = false;
                if (s < Stage) reveal = objs.Length;
                else if (s == Stage && !IsComplete)
                {
                    int total = Def.TotalParts(s), have = 0;
                    foreach (int i in Installed) have += i;
                    reveal = total > 0 ? Mathf.FloorToInt((float)have / total * objs.Length + 0.0001f) : 0;
                    dim = true;
                }

                for (int i = 0; i < objs.Length; i++)
                {
                    bool active = i < reveal;
                    var piece = pieceData[s][i];
                    var rend = objs[i].GetComponentInChildren<Renderer>(true);
                    Color c = dim ? Color.Lerp(piece.color, new Color(0.55f, 0.55f, 0.55f), 0.5f) : piece.color;
                    rend.sharedMaterial = MaterialLibrary.Get(c, piece.emissive && !dim);
                    if (active && !objs[i].activeSelf) objs[i].SetActive(true);
                    else if (!active) objs[i].SetActive(false);
                }
            }
        }

        // ---------- IInteractable ----------

        public override string GetPrompt(PlayerInteractor player)
        {
            if (IsComplete)
            {
                if (!Def.toggleable) return null;
                return Enabled ? $"Выключить: {Def.displayName}" : $"Включить: {Def.displayName}";
            }
            var held = player.Hands.Held;
            if (held == null) return null;
            int idx = FindRequirement(held.Def);
            if (idx < 0) return null;
            var req = Current.requirements[idx];
            return $"Установить {req.item.displayName} ({Installed[idx]}/{req.count})";
        }

        public override string GetInfo(PlayerInteractor player)
        {
            var sb = new StringBuilder();
            if (IsComplete)
            {
                sb.Append(Def.displayName).Append(": ").Append(StatusText(Status));
                return sb.ToString();
            }
            sb.Append($"{Def.displayName} — этап {Stage + 1}/{Def.stages.Length}: {Current.name}");
            var reqs = Current.requirements;
            if (reqs.Length > 0)
            {
                sb.Append("\nНужно: ");
                for (int i = 0; i < reqs.Length; i++)
                {
                    sb.Append($"{reqs[i].item.displayName} {Installed[i]}/{reqs[i].count}");
                    if (i < reqs.Length - 1) sb.Append(", ");
                }
            }
            if (Current.tool != ToolType.None) sb.Append("\nИнструмент: ").Append(ToolName(Current.tool));
            return sb.ToString();
        }

        private int FindRequirement(ItemDefinition def)
        {
            var reqs = Current.requirements;
            for (int i = 0; i < reqs.Length; i++)
                if (reqs[i].item == def && Installed[i] < reqs[i].count) return i;
            return -1;
        }

        public override void Interact(PlayerInteractor player)
        {
            if (IsComplete)
            {
                if (Def.toggleable)
                {
                    Enabled = !Enabled;
                    player.Hands.GetComponent<AudioSource>()?.PlayOneShot(ProceduralAudio.Click);
                }
                return;
            }

            var held = player.Hands.Held;
            if (held == null) return;
            int idx = FindRequirement(held.Def);
            if (idx < 0) return;

            int n = Mathf.Min(Current.requirements[idx].count - Installed[idx], held.Count);
            Installed[idx] += n;
            player.Hands.ConsumeHeld(n);
            player.Hands.GetComponent<AudioSource>()?.PlayOneShot(ProceduralAudio.Click);
            RefreshVisuals();

            if (AllInstalled && Current.tool == ToolType.None) CompleteStage(); // «руками»
        }

        // ---------- IToolTarget ----------

        public string GetToolPrompt(PlayerHands hands)
        {
            var tool = hands.ActiveTool;
            if (tool == ToolType.None) return null;
            var sb = new StringBuilder();
            if (!IsComplete && AllInstalled && Current.tool != ToolType.None)
            {
                if (tool == Current.tool) sb.Append($"[ЛКМ] удерживайте: {Current.name}");
                else sb.Append($"Нужен инструмент: {ToolName(Current.tool)}");
            }
            if (tool == ToolType.Hammer || tool == ToolType.Wrench)
            {
                if (sb.Length > 0) sb.Append('\n');
                sb.Append("[ПКМ] удерживайте: разобрать");
            }
            return sb.Length > 0 ? sb.ToString() : null;
        }

        public bool ToolWork(PlayerHands hands, ToolType tool, float dt, out float progress)
        {
            progress = 0f;
            if (IsComplete || !AllInstalled || Current.tool == ToolType.None || tool != Current.tool) return false;
            workTimer += dt;
            lastWork = Time.time;
            progress = workTimer / Mathf.Max(0.1f, Current.workSeconds);
            if (workTimer >= Current.workSeconds)
            {
                workTimer = 0f;
                CompleteStage();
            }
            return true;
        }

        public bool ToolDisassemble(PlayerHands hands, ToolType tool, float dt, out float progress)
        {
            progress = 0f;
            if (tool != ToolType.Hammer && tool != ToolType.Wrench) return false;
            float needed = GameBootstrap.Settings.disassembleSeconds;
            disTimer += dt;
            lastDis = Time.time;
            progress = disTimer / needed;
            if (disTimer >= needed)
            {
                disTimer = 0f;
                DisassembleStep();
            }
            return true;
        }

        /// <summary>Один шаг разборки: сначала вываливаем детали текущей стадии, потом откатываем стадию назад, потом убираем площадку.</summary>
        private void DisassembleStep()
        {
            if (!IsComplete && AnyInstalled)
            {
                SpawnParts(Current.requirements, Installed);
                for (int i = 0; i < Installed.Length; i++) Installed[i] = 0;
            }
            else if (Stage > 0)
            {
                Stage--;
                var reqs = Current.requirements;
                Installed = new int[reqs.Length];
                for (int i = 0; i < reqs.Length; i++) Installed[i] = reqs[i].count; // детали снова «лежат» на месте
            }
            else
            {
                Destroy(gameObject);
                return;
            }
            RefreshVisuals();
        }

        private void SpawnParts(StageRequirement[] reqs, int[] counts)
        {
            var truck = FindFirstObjectByType<TruckController>();
            Vector3 carry = truck != null ? truck.Body.linearVelocity : Vector3.zero;
            for (int i = 0; i < reqs.Length; i++)
            {
                var def = reqs[i].item;
                if (def.stackable)
                {
                    if (counts[i] > 0) SpawnOne(def, counts[i], carry);
                }
                else for (int k = 0; k < counts[i]; k++) SpawnOne(def, 1, carry);
            }
        }

        private void SpawnOne(ItemDefinition def, int count, Vector3 carry)
        {
            Vector3 pos = transform.position + transform.up * (Def.colliderHeight + 0.3f) +
                          new Vector3(Random.Range(-0.2f, 0.2f), Random.Range(0f, 0.3f), Random.Range(-0.2f, 0.2f));
            var item = ItemFactory.Create(def, count, pos, Random.rotation);
            item.Body.linearVelocity = carry + Random.insideUnitSphere * 0.8f;
            item.Body.angularVelocity = Random.insideUnitSphere * 2f;
        }

        // ---------- Обновление ----------

        private void Update()
        {
            if (Time.time - lastWork > 0.3f) workTimer = 0f;
            if (Time.time - lastDis > 0.3f) disTimer = 0f;

            if (indicator != null)
            {
                bool show = IsComplete;
                if (indicator.gameObject.activeSelf != show) indicator.gameObject.SetActive(show);
                if (show)
                {
                    Color c = Status == ModuleStatus.Working ? new Color(0.2f, 1f, 0.3f)
                        : Status == ModuleStatus.Off ? new Color(0.45f, 0.45f, 0.45f)
                        : new Color(1f, 0.25f, 0.2f);
                    indicator.sharedMaterial = MaterialLibrary.Get(c, true);
                }
            }
            if (lamp != null) lamp.enabled = IsComplete && Status == ModuleStatus.Working;
        }

        public static string ToolName(ToolType t)
        {
            switch (t)
            {
                case ToolType.Screwdriver: return "шуруповёрт";
                case ToolType.Wrench: return "гаечный ключ";
                case ToolType.Hammer: return "молоток";
                default: return "руки";
            }
        }

        public static string StatusText(ModuleStatus s)
        {
            switch (s)
            {
                case ModuleStatus.Working: return "работает";
                case ModuleStatus.Idle: return "готово";
                case ModuleStatus.Off: return "выключено";
                case ModuleStatus.NoPower: return "нет заряда";
                case ModuleStatus.NoWater: return "нет чистой воды";
                case ModuleStatus.NoResource: return "нет ресурса";
                case ModuleStatus.DirtyFull: return "некуда сливать";
                case ModuleStatus.MissingRequirement: return "не подключено (нужны другие модули)";
                case ModuleStatus.Night: return "ночь";
                default: return "";
            }
        }
    }
}
