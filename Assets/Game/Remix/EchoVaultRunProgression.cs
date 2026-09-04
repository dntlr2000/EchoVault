using System;
using UnityEngine;

namespace CodexRemix1.Game
{
    public enum EchoVaultRunKind
    {
        Representative = 0,
        Remix = 1
    }

    [Serializable]
    public sealed class EchoVaultRunDescriptor
    {
        public int schema = 1;
        public int runIndex;
        public int tier;
        public int seed;
        public string recipeHash = string.Empty;
        public string catalogHash = string.Empty;
        public string finalBlueprintHash = string.Empty;
        public int attempt;

        // PlayerPrefs와 로그에 보존할 독립 Run Descriptor 복사본을 만듭니다.
        public EchoVaultRunDescriptor DeepClone()
        {
            return JsonUtility.FromJson<EchoVaultRunDescriptor>(JsonUtility.ToJson(this));
        }

        // 재현과 고객 지원에 사용할 compact JSON으로 직렬화합니다.
        public string ToJson()
        {
            return JsonUtility.ToJson(this);
        }
    }

    public static class EchoVaultRunProgression
    {
        private const string Prefix = "CodexRemix1.EchoVault.M7.";
        private const string RepresentativeCompletedKey = Prefix + "RepresentativeCompleted";
        private const string RemixClearCountKey = Prefix + "RemixClearCount";
        private const string InstallationSeedKey = Prefix + "InstallationSeed";
        private const string LastDescriptorKey = Prefix + "LastDescriptor";

        public static bool IsRemixUnlocked
        {
            get { return PlayerPrefs.GetInt(RepresentativeCompletedKey, 0) == 1; }
        }

        public static int RemixClearCount
        {
            get { return Mathf.Max(0, PlayerPrefs.GetInt(RemixClearCountKey, 0)); }
        }

        // 완료한 런 종류에 따라 Remix 해금 또는 다음 난이도 진행을 한 번 기록합니다.
        public static void RecordCompletion(EchoVaultRunKind runKind)
        {
            if (runKind == EchoVaultRunKind.Representative)
            {
                PlayerPrefs.SetInt(RepresentativeCompletedKey, 1);
            }
            else
            {
                PlayerPrefs.SetInt(RemixClearCountKey, RemixClearCount + 1);
            }
            PlayerPrefs.Save();
        }

        // 설치별 무작위 기준값과 런 인덱스에서 각 재시도 후보의 재현 가능한 seed를 만듭니다.
        public static int CreateCandidateSeed(int runIndex, int tier, int attempt)
        {
            return DeriveCandidateSeed(GetOrCreateInstallationSeed(), runIndex, tier, attempt);
        }

        // 명시된 기준 seed로 플랫폼과 프레임 시간에 독립적인 32비트 RunSeed를 계산합니다.
        public static int DeriveCandidateSeed(int installationSeed, int runIndex, int tier, int attempt)
        {
            unchecked
            {
                uint value = (uint)installationSeed;
                value ^= (uint)Mathf.Max(0, runIndex) * 0x9E3779B9u;
                value ^= (uint)Mathf.Clamp(tier, 0, EchoVaultRemixTierPreset.MaximumTier) * 0x85EBCA6Bu;
                value ^= (uint)Mathf.Max(0, attempt) * 0xC2B2AE35u;
                value ^= value >> 16;
                value *= 0x7FEB352Du;
                value ^= value >> 15;
                value *= 0x846CA68Bu;
                value ^= value >> 16;
                return (int)(value == 0u ? 0xA341316Cu : value);
            }
        }

        // 가장 최근에 Build와 제품 계약을 통과한 Remix descriptor를 저장합니다.
        public static void StoreLastValidDescriptor(EchoVaultRunDescriptor descriptor)
        {
            if (descriptor == null)
                return;
            PlayerPrefs.SetString(LastDescriptorKey, descriptor.ToJson());
            PlayerPrefs.Save();
        }

        // 마지막 유효 descriptor를 손상된 저장값에 안전하게 복원합니다.
        public static bool TryGetLastValidDescriptor(out EchoVaultRunDescriptor descriptor)
        {
            descriptor = null;
            string json = PlayerPrefs.GetString(LastDescriptorKey, string.Empty);
            if (string.IsNullOrWhiteSpace(json))
                return false;
            try
            {
                descriptor = JsonUtility.FromJson<EchoVaultRunDescriptor>(json);
                return descriptor != null && descriptor.schema == 1 &&
                    !string.IsNullOrWhiteSpace(descriptor.finalBlueprintHash);
            }
            catch (ArgumentException)
            {
                descriptor = null;
                return false;
            }
        }

        // 자동 검증이 사용자 진행 데이터를 남기지 않도록 M7 전용 키만 제거합니다.
        public static void ClearForTests()
        {
            PlayerPrefs.DeleteKey(RepresentativeCompletedKey);
            PlayerPrefs.DeleteKey(RemixClearCountKey);
            PlayerPrefs.DeleteKey(InstallationSeedKey);
            PlayerPrefs.DeleteKey(LastDescriptorKey);
            PlayerPrefs.Save();
        }

        // 최초 실행에만 임의 기준 seed를 만들고 이후 모든 런에서 재사용합니다.
        private static int GetOrCreateInstallationSeed()
        {
            if (PlayerPrefs.HasKey(InstallationSeedKey))
                return PlayerPrefs.GetInt(InstallationSeedKey);
            int seed = RogueDungeonLab.DungeonStageSeedResolver.CreateRandomSeed();
            PlayerPrefs.SetInt(InstallationSeedKey, seed);
            PlayerPrefs.Save();
            return seed;
        }
    }

    public static class EchoVaultRunCoordinator
    {
        private static bool hasPendingRequest;
        private static EchoVaultRunKind pendingKind;
        private static EchoVaultRunDescriptor pendingDescriptor;

        public static EchoVaultRunKind CurrentKind { get; private set; }
        public static EchoVaultRunDescriptor CurrentDescriptor { get; private set; }

        // 도메인 재사용과 무관하게 새 Player 프로세스의 런 선택 메모리를 초기화합니다.
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics()
        {
            hasPendingRequest = false;
            pendingKind = EchoVaultRunKind.Representative;
            pendingDescriptor = null;
            CurrentKind = EchoVaultRunKind.Representative;
            CurrentDescriptor = null;
        }

        // Scene 시작 시 명시 요청을 우선하고 제품 재실행에서는 해금된 Remix를 기본 선택합니다.
        public static EchoVaultRunKind ConsumeRequestedKind()
        {
            if (hasPendingRequest)
            {
                hasPendingRequest = false;
                CurrentKind = pendingKind;
                CurrentDescriptor = pendingDescriptor != null ? pendingDescriptor.DeepClone() : null;
                pendingDescriptor = null;
                return CurrentKind;
            }

            CurrentKind = !Application.isEditor && EchoVaultRunProgression.IsRemixUnlocked
                ? EchoVaultRunKind.Remix
                : EchoVaultRunKind.Representative;
            CurrentDescriptor = null;
            return CurrentKind;
        }

        // 다음 Scene이 새 진행도의 Remix Run을 생성하게 예약합니다.
        public static void RequestNextRemixRun()
        {
            pendingKind = EchoVaultRunKind.Remix;
            pendingDescriptor = null;
            hasPendingRequest = true;
        }

        // 테스트나 메뉴가 대표 Baked Stage를 명시적으로 선택하게 합니다.
        public static void RequestRepresentativeRun()
        {
            pendingKind = EchoVaultRunKind.Representative;
            pendingDescriptor = null;
            hasPendingRequest = true;
        }

        // 실패·재시작 시 현재 Remix descriptor의 동일 seed와 Tier를 다음 Scene에 전달합니다.
        public static void RequestCurrentRunRestart()
        {
            pendingKind = CurrentKind;
            pendingDescriptor = CurrentDescriptor != null ? CurrentDescriptor.DeepClone() : null;
            hasPendingRequest = true;
        }

        // Bootstrap이 실제로 Build를 통과한 descriptor를 현재 런으로 확정합니다.
        public static void SetCurrentDescriptor(EchoVaultRunDescriptor descriptor)
        {
            CurrentKind = descriptor != null ? EchoVaultRunKind.Remix : EchoVaultRunKind.Representative;
            CurrentDescriptor = descriptor != null ? descriptor.DeepClone() : null;
        }
    }
}
