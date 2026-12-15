using UnityEngine;

namespace MezhduParami
{
    public enum PlayerSkin { Male, Female }

    [DisallowMultipleComponent]
    public sealed class PlayerAppearance : MonoBehaviour
    {
        public SpriteRenderer Visual;
        public Animator Animator;
        public RuntimeAnimatorController MaleController, FemaleController;
        public Sprite MaleIdle, FemaleIdle;
        public PlayerSkin CurrentSkin { get; private set; }
        public static PlayerSkin SelectedSkin { get; private set; }
        public static bool HasSelection { get; private set; }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        public static void ResetSelection()
        {
            SelectedSkin = PlayerSkin.Male;
            HasSelection = false;
        }

        private void Awake() => Apply(SelectedSkin);

        public void SelectSkin(bool female)
        {
            var skin = female ? PlayerSkin.Female : PlayerSkin.Male;
            if (!Apply(skin)) return;
            SelectedSkin = skin;
            HasSelection = true;
        }

        private bool Apply(PlayerSkin skin)
        {
            var controller = skin == PlayerSkin.Female ? FemaleController : MaleController;
            var idle = skin == PlayerSkin.Female ? FemaleIdle : MaleIdle;
            if (Visual == null || Animator == null || controller == null || idle == null)
            {
                Debug.LogError("Player appearance is not configured.", this);
                return false;
            }
            CurrentSkin = skin;
            Animator.runtimeAnimatorController = controller;
            Animator.Rebind();
            var motor = GetComponent<PlayerMotor>();
            if (motor != null) motor.ResetFacing();
            Animator.speed = 0f;
            Visual.sprite = idle;
            return true;
        }
    }
}
