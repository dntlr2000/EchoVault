using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using RogueDungeonLab;
using UnityEngine;

namespace CodexRemix1.Game
{
    public sealed class EchoVaultRemixMissionPlanner : ScriptableObject, IDungeonBlueprintPostprocessor
    {
        private const ulong PlannerStream = 0x45564D495353494FUL;
        private static readonly Vector2Int[] Directions =
        {
            Vector2Int.right,
            Vector2Int.left,
            Vector2Int.up,
            Vector2Int.down
        };

        private EchoVaultRemixTierPreset preset;

        public EchoVaultRemixTierPreset Preset { get { return preset; } }

        // 런타임 StageDefinition이 사용할 Tier별 결정적 Planner 인스턴스를 만듭니다.
        public static EchoVaultRemixMissionPlanner Create(EchoVaultRemixTierPreset tierPreset)
        {
            EchoVaultRemixMissionPlanner planner = CreateInstance<EchoVaultRemixMissionPlanner>();
            planner.name = "EchoVault_Remix_MissionPlanner_Tier_" + (tierPreset != null ? tierPreset.Tier : -1);
            planner.hideFlags = HideFlags.HideAndDontSave;
            planner.Configure(tierPreset);
            return planner;
        }

        // 이 Planner가 배치할 위협 수량과 구조 조건을 지정합니다.
        public void Configure(EchoVaultRemixTierPreset tierPreset)
        {
            preset = tierPreset ?? throw new ArgumentNullException(nameof(tierPreset));
        }

        // 절차 지형에 진행 가능한 ECHO VAULT 임무와 Tier별 위협을 결정적으로 배치합니다.
        public DungeonBlueprint Process(
            DungeonBlueprint source,
            DungeonBlueprintPostprocessContext context)
        {
            if (source == null)
                throw new ArgumentNullException(nameof(source));
            if (context == null)
                throw new ArgumentNullException(nameof(context));
            if (preset == null)
                throw new InvalidOperationException("Remix tier preset is not configured.");
            if (!string.Equals(context.StageId, EchoVaultStageContract.RemixStageId, StringComparison.Ordinal))
                throw new InvalidOperationException("Remix planner received an unexpected stage ID.");
            if (source.rooms == null || source.rooms.Count < 6)
                throw new InvalidOperationException("Remix layout requires at least six rooms.");

            Dictionary<Vector2Int, DungeonCellRecord> floor = source.cells
                .Where(cell => cell != null && (cell.flags & DungeonCellFlags.Floor) != 0)
                .ToDictionary(cell => cell.coordinate, cell => cell);
            if (!floor.ContainsKey(source.entrance) || !floor.ContainsKey(source.exit))
                throw new InvalidOperationException("Remix layout endpoints are not floor cells.");

            // 제품 extraction/core가 입구·출구 역할도 소유하므로 겹치는 LevelMaker 기본 marker를 제거합니다.
            source.spawns.Clear();
            HashSet<Vector2Int> occupied = new HashSet<Vector2Int>();
            List<RoomCandidate> rooms = BuildRoomCandidates(source, floor, context.Seed);
            RoomCandidate entranceRoom = FindContainingRoom(rooms, source.entrance);
            RoomCandidate vaultRoom = FindContainingRoom(rooms, source.exit);
            if (entranceRoom == null || vaultRoom == null || entranceRoom.Room.roomId == vaultRoom.Room.roomId)
                throw new InvalidOperationException("Remix entrance and vault require distinct rooms.");

            List<RoomCandidate> relayRooms = rooms
                .Where(room => room != entranceRoom && room != vaultRoom)
                .OrderByDescending(room => room.MaximumDistance)
                .ThenBy(room => room.RandomOrder)
                .ToList();
            if (relayRooms.Count < 2)
                throw new InvalidOperationException("Remix layout has too few distinct relay rooms.");
            RoomCandidate relayRoomA = relayRooms[0];
            RoomCandidate relayRoomB = relayRooms
                .Skip(1)
                .OrderByDescending(room => Manhattan(room.Center, relayRoomA.Center))
                .ThenByDescending(room => room.MaximumDistance)
                .ThenBy(room => room.RandomOrder)
                .First();

            Vector2Int extractionCell = source.entrance;
            Vector2Int coreCell = TakeRoomCell(vaultRoom, occupied, context.Seed, 10, true);
            Vector2Int relayCellA = TakeRoomCell(relayRoomA, occupied, context.Seed, 20, true);
            Vector2Int relayCellB = TakeRoomCell(relayRoomB, occupied, context.Seed, 30, true);
            occupied.Add(extractionCell);
            AddSpawn(source, context, EchoVaultStageContract.ExtractionKey, DungeonSpawnCategory.Gimmick,
                extractionCell, 0, 0f, "Extraction", "mission:extraction");
            AddSpawn(source, context, EchoVaultStageContract.VaultCoreKey, DungeonSpawnCategory.Gimmick,
                coreCell, 0, 0f, "VaultCore", "mission:vault-core");
            AddSpawn(source, context, EchoVaultStageContract.RelayKey, DungeonSpawnCategory.Gimmick,
                relayCellA, 0, 0f, "RelayA", "mission:relay");
            AddSpawn(source, context, EchoVaultStageContract.RelayKey, DungeonSpawnCategory.Gimmick,
                relayCellB, 1, 180f, "RelayB", "mission:relay");

            Vector2Int gateCell = SelectBypassGateCell(
                source,
                floor,
                occupied,
                new[] { extractionCell, coreCell, relayCellA, relayCellB },
                context.Seed);
            occupied.Add(gateCell);
            AddSpawn(source, context, EchoVaultStageContract.EmergencyGateKey, DungeonSpawnCategory.Gimmick,
                gateCell, 0, ResolveCorridorYaw(gateCell, floor), "EmergencyGate", "mission:optional-shortcut");

            List<Vector2Int> corridorCells = floor.Values
                .Where(cell => string.IsNullOrEmpty(cell.roomId) && !occupied.Contains(cell.coordinate))
                .Select(cell => cell.coordinate)
                .OrderBy(cell => StableOrder(context.Seed, cell, 40))
                .ToList();
            for (int index = 0; index < preset.LaserGridCount; index++)
            {
                Vector2Int cell = TakeCell(corridorCells, occupied, 1);
                AddSpawn(source, context, EchoVaultStageContract.LaserGridKey, DungeonSpawnCategory.Gimmick,
                    cell, index, ResolveCorridorYaw(cell, floor), "LaserGrid", "hazard:laser");
            }

            List<Vector2Int> threatCells = rooms
                .Where(room => room != entranceRoom)
                .SelectMany(room => room.InteriorCells)
                .Where(cell => floor[cell].distanceFromEntrance >= 4)
                .Distinct()
                .OrderBy(cell => StableOrder(context.Seed, cell, 50))
                .ToList();
            AddRepeatedSpawns(source, context, threatCells, occupied, EchoVaultStageContract.TurretKey,
                DungeonSpawnCategory.Enemy, preset.TurretCount, 60, "Turret", "threat:turret");
            AddRepeatedSpawns(source, context, threatCells, occupied, EchoVaultStageContract.PatrolOrbKey,
                DungeonSpawnCategory.Enemy, preset.PatrolOrbCount, 70, "PatrolOrb", "threat:patrol");
            AddRepeatedSpawns(source, context, threatCells, occupied, EchoVaultStageContract.PowerCellKey,
                DungeonSpawnCategory.Destructible, preset.PowerCellCount, 80, "PowerCell", "hazard:power-cell");

            List<Vector2Int> rewardCells = rooms
                .Where(room => room != entranceRoom && room != vaultRoom && room != relayRoomA && room != relayRoomB)
                .SelectMany(room => room.InteriorCells)
                .OrderBy(cell => StableOrder(context.Seed, cell, 90))
                .ToList();
            Vector2Int cacheCell = TakeCell(rewardCells.Count > 0 ? rewardCells : threatCells, occupied, 1);
            AddSpawn(source, context, EchoVaultStageContract.DataCacheKey, DungeonSpawnCategory.Prop,
                cacheCell, 0, ResolveQuarterTurn(context.Seed, cacheCell, 90), "DataCache", "reward:optional");

            if (!ValidateBlueprint(source, preset, out string failure))
                throw new InvalidOperationException(failure);
            return source;
        }

        // 완성된 Remix Blueprint의 수량, Stable ID, 방 분리와 비상문 우회 가능성을 검사합니다.
        public static bool ValidateBlueprint(
            DungeonBlueprint blueprint,
            EchoVaultRemixTierPreset tierPreset,
            out string failure)
        {
            if (blueprint == null || tierPreset == null)
            {
                failure = "Remix Blueprint or tier preset is missing.";
                return false;
            }

            IReadOnlyDictionary<string, int> expected = tierPreset.CreateExpectedContentCounts();
            HashSet<string> ids = new HashSet<string>(StringComparer.Ordinal);
            foreach (DungeonSpawnRecord spawn in blueprint.spawns)
            {
                if (spawn == null || !ids.Add(spawn.spawnId ?? string.Empty))
                {
                    failure = "Remix Stable IDs are missing or duplicated.";
                    return false;
                }
            }
            foreach (KeyValuePair<string, int> pair in expected)
            {
                int actual = blueprint.spawns.Count(spawn => spawn != null && spawn.contentKey == pair.Key);
                if (actual != pair.Value)
                {
                    failure = pair.Key + " count mismatch: expected=" + pair.Value + " actual=" + actual;
                    return false;
                }
            }

            List<DungeonSpawnRecord> relays = blueprint.spawns
                .Where(spawn => spawn != null && spawn.contentKey == EchoVaultStageContract.RelayKey)
                .ToList();
            DungeonSpawnRecord core = blueprint.spawns.FirstOrDefault(spawn =>
                spawn != null && spawn.contentKey == EchoVaultStageContract.VaultCoreKey);
            DungeonSpawnRecord extraction = blueprint.spawns.FirstOrDefault(spawn =>
                spawn != null && spawn.contentKey == EchoVaultStageContract.ExtractionKey);
            DungeonSpawnRecord gate = blueprint.spawns.FirstOrDefault(spawn =>
                spawn != null && spawn.contentKey == EchoVaultStageContract.EmergencyGateKey);
            if (relays.Count != 2 || core == null || extraction == null || gate == null ||
                relays[0].roomId == relays[1].roomId || relays.Any(relay => relay.roomId == core.roomId) ||
                extraction.cell != blueprint.entrance)
            {
                failure = "Remix mission objectives are not separated across the required rooms.";
                return false;
            }

            HashSet<Vector2Int> floor = new HashSet<Vector2Int>(blueprint.cells
                .Where(cell => cell != null && (cell.flags & DungeonCellFlags.Floor) != 0)
                .Select(cell => cell.coordinate));
            HashSet<Vector2Int> reachable = CollectReachable(blueprint.entrance, floor, gate.cell);
            if (!reachable.Contains(core.cell) || !reachable.Contains(extraction.cell) ||
                relays.Any(relay => !reachable.Contains(relay.cell)))
            {
                failure = "Closing the Remix emergency gate removes the mandatory alternate route.";
                return false;
            }

            failure = string.Empty;
            return true;
        }

        // 방별 내부 셀, 최대 진행도와 결정적 tie-break 값을 계산합니다.
        private static List<RoomCandidate> BuildRoomCandidates(
            DungeonBlueprint blueprint,
            IReadOnlyDictionary<Vector2Int, DungeonCellRecord> floor,
            int seed)
        {
            List<RoomCandidate> result = new List<RoomCandidate>();
            for (int index = 0; index < blueprint.rooms.Count; index++)
            {
                DungeonRoomRecord room = blueprint.rooms[index];
                if (room == null)
                    continue;
                List<Vector2Int> all = floor.Values
                    .Where(cell => cell.roomId == room.roomId)
                    .Select(cell => cell.coordinate)
                    .ToList();
                List<Vector2Int> interior = all.Where(cell =>
                    cell.x > room.bounds.xMin && cell.x < room.bounds.xMax - 1 &&
                    cell.y > room.bounds.yMin && cell.y < room.bounds.yMax - 1).ToList();
                if (interior.Count == 0)
                    interior = all;
                result.Add(new RoomCandidate(
                    room,
                    interior,
                    all.Count > 0 ? all.Max(cell => floor[cell].distanceFromEntrance) : 0,
                    DungeonStableRandomStreams.DeriveChildSeed(seed, PlannerStream, 1,
                        room.bounds.x, room.bounds.y, index)));
            }
            return result;
        }

        // 지정 셀을 포함하는 방 후보를 반환합니다.
        private static RoomCandidate FindContainingRoom(IEnumerable<RoomCandidate> rooms, Vector2Int cell)
        {
            return rooms.FirstOrDefault(room => room.Room.bounds.Contains(cell));
        }

        // 방 내부에서 진행도 우선순위와 seed tie-break를 반영한 비어 있는 셀을 선택합니다.
        private static Vector2Int TakeRoomCell(
            RoomCandidate room,
            HashSet<Vector2Int> occupied,
            int seed,
            int salt,
            bool preferFar)
        {
            IOrderedEnumerable<Vector2Int> ordered = preferFar
                ? room.InteriorCells.OrderByDescending(cell => Manhattan(cell, room.Center))
                : room.InteriorCells.OrderBy(cell => Manhattan(cell, room.Center));
            List<Vector2Int> cells = ordered.ThenBy(cell => StableOrder(seed, cell, salt)).ToList();
            return TakeCell(cells, occupied, 1);
        }

        // 필수 목표를 차단하지 않는 단일 폭 순환 복도 셀을 비상문 위치로 고릅니다.
        private static Vector2Int SelectBypassGateCell(
            DungeonBlueprint blueprint,
            IReadOnlyDictionary<Vector2Int, DungeonCellRecord> floorRecords,
            HashSet<Vector2Int> occupied,
            IReadOnlyList<Vector2Int> mandatoryCells,
            int seed)
        {
            HashSet<Vector2Int> floor = new HashSet<Vector2Int>(floorRecords.Keys);
            int maximumDistance = Mathf.Max(1, floorRecords.Values.Max(cell => cell.distanceFromEntrance));
            List<Vector2Int> candidates = floorRecords.Values
                .Where(cell => string.IsNullOrEmpty(cell.roomId) &&
                    !occupied.Contains(cell.coordinate) &&
                    cell.distanceFromEntrance >= 4 &&
                    IsStraightCorridor(cell.coordinate, floor))
                .Select(cell => cell.coordinate)
                .OrderBy(cell => Mathf.Abs(floorRecords[cell].distanceFromEntrance - maximumDistance / 2))
                .ThenBy(cell => StableOrder(seed, cell, 100))
                .ToList();
            foreach (Vector2Int candidate in candidates)
            {
                HashSet<Vector2Int> reachable = CollectReachable(blueprint.entrance, floor, candidate);
                if (mandatoryCells.All(reachable.Contains))
                    return candidate;
            }
            throw new InvalidOperationException("No optional shortcut cell can host the Remix emergency gate.");
        }

        // 같은 Content Key의 Tier별 수량을 서로 겹치지 않는 방 셀에 추가합니다.
        private static void AddRepeatedSpawns(
            DungeonBlueprint blueprint,
            DungeonBlueprintPostprocessContext context,
            List<Vector2Int> candidates,
            HashSet<Vector2Int> occupied,
            string contentKey,
            DungeonSpawnCategory category,
            int count,
            int salt,
            string name,
            string roleTag)
        {
            List<Vector2Int> ordered = candidates
                .OrderBy(cell => StableOrder(context.Seed, cell, salt))
                .ToList();
            for (int index = 0; index < count; index++)
            {
                Vector2Int cell = TakeCell(ordered, occupied, 1);
                AddSpawn(blueprint, context, contentKey, category, cell, index,
                    ResolveQuarterTurn(context.Seed, cell, salt + index), name, roleTag);
            }
        }

        // 후보 목록에서 기존 배치와 최소 Manhattan 간격을 지키는 첫 셀을 소비합니다.
        private static Vector2Int TakeCell(
            IList<Vector2Int> candidates,
            HashSet<Vector2Int> occupied,
            int minimumSpacing)
        {
            for (int index = 0; index < candidates.Count; index++)
            {
                Vector2Int candidate = candidates[index];
                if (occupied.Any(other => Manhattan(candidate, other) <= minimumSpacing))
                    continue;
                occupied.Add(candidate);
                return candidate;
            }
            throw new InvalidOperationException("Remix layout has insufficient placement clearance.");
        }

        // 선택된 셀을 hash에 포함되는 제품 Content spawn 레코드로 변환합니다.
        private static void AddSpawn(
            DungeonBlueprint blueprint,
            DungeonBlueprintPostprocessContext context,
            string contentKey,
            DungeonSpawnCategory category,
            Vector2Int cell,
            int index,
            float yaw,
            string instanceName,
            string roleTag)
        {
            DungeonCellRecord floorCell = blueprint.cells.First(record => record != null && record.coordinate == cell);
            int maximumDistance = Mathf.Max(1, blueprint.cells.Max(record => record != null ? record.distanceFromEntrance : 0));
            blueprint.spawns.Add(new DungeonSpawnRecord
            {
                spawnId = CreateStableId(context.Seed, contentKey, index),
                category = category,
                contentKey = contentKey,
                instanceName = "Remix_" + instanceName + "_" + (index + 1).ToString("00", CultureInfo.InvariantCulture),
                cell = cell,
                localPosition = CellToLocalPosition(blueprint.grid, cell),
                yawDegrees = yaw,
                localScale = Vector3.one,
                roomId = floorCell.roomId ?? string.Empty,
                progression = Mathf.Clamp01((float)floorCell.distanceFromEntrance / maximumDistance),
                tags = new List<string> { "remix", "tier:" + (context.RequestId ?? string.Empty), roleTag },
                variantSeed = unchecked((int)DungeonStableRandomStreams.DeriveChildSeed(
                    context.Seed, PlannerStream, (int)category, cell.x, cell.y, index))
            });
        }

        // seed, Content Key와 종류 내 순번으로 런마다 재현되는 Stable ID를 만듭니다.
        private static string CreateStableId(int seed, string contentKey, int index)
        {
            string slug = contentKey.Replace("echo.", string.Empty).Replace('.', '-').Replace('_', '-');
            return "remix:v1:" + unchecked((uint)seed).ToString("x8", CultureInfo.InvariantCulture) +
                   ":" + slug + ":" + index.ToString("00", CultureInfo.InvariantCulture);
        }

        // Blueprint 셀을 생성 메시와 같은 중심 기준 로컬 미터 좌표로 변환합니다.
        private static Vector3 CellToLocalPosition(DungeonGridRecord grid, Vector2Int cell)
        {
            return new Vector3(
                (cell.x - (grid.width - 1) * 0.5f) * grid.cellSize,
                0f,
                (cell.y - (grid.depth - 1) * 0.5f) * grid.cellSize);
        }

        // 단일 폭 직선 복도인지 네 이웃의 반대 방향 연결로 판정합니다.
        private static bool IsStraightCorridor(Vector2Int cell, ISet<Vector2Int> floor)
        {
            bool horizontal = floor.Contains(cell + Vector2Int.left) && floor.Contains(cell + Vector2Int.right);
            bool vertical = floor.Contains(cell + Vector2Int.down) && floor.Contains(cell + Vector2Int.up);
            return horizontal ^ vertical;
        }

        // 통로의 진행 축과 비상문·레이저의 forward 축을 일치시키는 yaw를 반환합니다.
        private static float ResolveCorridorYaw(
            Vector2Int cell,
            IReadOnlyDictionary<Vector2Int, DungeonCellRecord> floor)
        {
            bool horizontal = floor.ContainsKey(cell + Vector2Int.left) && floor.ContainsKey(cell + Vector2Int.right);
            return horizontal ? 90f : 0f;
        }

        // seed와 셀에서 네 방향 회전 중 하나를 결정합니다.
        private static float ResolveQuarterTurn(int seed, Vector2Int cell, int salt)
        {
            return (float)(StableOrder(seed, cell, salt) % 4UL) * 90f;
        }

        // 후보 순서를 플랫폼 정렬 구현과 무관한 64비트 값으로 결정합니다.
        private static ulong StableOrder(int seed, Vector2Int cell, int salt)
        {
            return DungeonStableRandomStreams.DeriveChildSeed(seed, PlannerStream, salt, cell.x, cell.y, 0);
        }

        // 선택한 한 셀을 제외한 floor 그래프에서 도달 가능한 셀을 수집합니다.
        private static HashSet<Vector2Int> CollectReachable(
            Vector2Int start,
            ISet<Vector2Int> floor,
            Vector2Int blocked)
        {
            HashSet<Vector2Int> visited = new HashSet<Vector2Int>();
            if (!floor.Contains(start) || start == blocked)
                return visited;
            Queue<Vector2Int> queue = new Queue<Vector2Int>();
            visited.Add(start);
            queue.Enqueue(start);
            while (queue.Count > 0)
            {
                Vector2Int current = queue.Dequeue();
                for (int index = 0; index < Directions.Length; index++)
                {
                    Vector2Int next = current + Directions[index];
                    if (next != blocked && floor.Contains(next) && visited.Add(next))
                        queue.Enqueue(next);
                }
            }
            return visited;
        }

        // 두 셀 사이의 격자 거리를 반환합니다.
        private static int Manhattan(Vector2Int left, Vector2Int right)
        {
            return Mathf.Abs(left.x - right.x) + Mathf.Abs(left.y - right.y);
        }

        private sealed class RoomCandidate
        {
            public DungeonRoomRecord Room { get; private set; }
            public List<Vector2Int> InteriorCells { get; private set; }
            public int MaximumDistance { get; private set; }
            public ulong RandomOrder { get; private set; }
            public Vector2Int Center
            {
                get
                {
                    return new Vector2Int(
                        Room.bounds.xMin + Room.bounds.width / 2,
                        Room.bounds.yMin + Room.bounds.height / 2);
                }
            }

            // 방 데이터와 Planner가 반복 사용할 파생 값을 하나로 묶습니다.
            public RoomCandidate(
                DungeonRoomRecord room,
                List<Vector2Int> interiorCells,
                int maximumDistance,
                ulong randomOrder)
            {
                Room = room;
                InteriorCells = interiorCells;
                MaximumDistance = maximumDistance;
                RandomOrder = randomOrder;
            }
        }
    }
}
