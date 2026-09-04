using AiCharacterKit.Core;
using AiCharacterKit.Unity.Actions;
using UnityEngine;

namespace CodexRemix1.Game
{
    public abstract class NoraActionHandlerBase : NpcActionHandlerBase
    {
        [SerializeField] protected MissionDirector missionDirector;
        [SerializeField] protected DungeonStageBootstrap bootstrap;
        [SerializeField] protected PlayerDroneController player;

        public int ExecutionCount { get; protected set; }

        // 정지·실패·결과 화면에서 늦게 도착한 AI 응답이 게임 상태를 바꾸지 못하게 공통 거부합니다.
        public override bool CanExecute(NpcActionContext context, out string rejectionReason)
        {
            if (!base.CanExecute(context, out rejectionReason)) return false;
            ResolveReferences();
            if (GameSessionController.IsSimulationSuspended)
            {
                rejectionReason = "게임이 일시정지되었거나 임무가 종료되어 행동을 실행하지 않습니다.";
                return false;
            }
            if (context != null
                && context.Request != null
                && !NoraRuntimeContextProvider.MatchesCurrentState(
                    context.Request.Grounding,
                    missionDirector,
                    player,
                    bootstrap))
            {
                rejectionReason = "요청 뒤 게임 상태가 변경되어 오래된 행동을 실행하지 않습니다. 다시 요청해 주세요.";
                return false;
            }
            return true;
        }

        // Scene Builder와 테스트가 동일한 미션 권한 참조를 명시적으로 연결하게 합니다.
        public void Configure(
            MissionDirector mission,
            DungeonStageBootstrap stageBootstrap,
            PlayerDroneController playerController)
        {
            missionDirector = mission;
            bootstrap = stageBootstrap;
            player = playerController;
        }

        // 장면 재생 순서와 동적 로드를 고려해 비어 있는 권한 참조를 안전하게 보강합니다.
        protected void ResolveReferences()
        {
            if (missionDirector == null)
                missionDirector = MissionDirector.Instance != null
                    ? MissionDirector.Instance
                    : FindAnyObjectByType<MissionDirector>();
            if (bootstrap == null)
                bootstrap = FindAnyObjectByType<DungeonStageBootstrap>();
            if (player == null)
                player = FindAnyObjectByType<PlayerDroneController>();
        }

        // 성공적으로 적용된 소비자 행동의 실행 횟수를 한 번 기록합니다.
        protected void RecordExecution()
        {
            ExecutionCount++;
        }
    }
}
