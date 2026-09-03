using UnityEngine;

namespace CodexRemix1.Game
{
    public interface IInteractable
    {
        string InteractionPrompt { get; }

        // 현재 상호작용자가 이 대상을 사용할 수 있는지 확인합니다.
        bool CanInteract(GameObject interactor);

        // 상호작용자의 요청을 대상의 게임 규칙에 따라 처리합니다.
        void Interact(GameObject interactor);
    }

    public interface IDamageable
    {
        bool IsAlive { get; }

        // 피해량과 원인을 받아 체력 또는 파괴 상태에 반영합니다.
        bool TakeDamage(float amount, GameObject source);
    }

    public interface IStunnable
    {
        // 지정한 시간 동안 적의 행동을 중지합니다.
        void Stun(float duration);
    }
}
