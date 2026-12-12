using UnityEngine.InputSystem;
using UnityGameFramework.Runtime;
using ProcedureOwner = GameFramework.Fsm.IFsm<GameFramework.Procedure.IProcedureManager>;

namespace ToyBoxNightmare
{
    /// <summary>
    /// 게임오버 상태. R 키를 누르면 ProcedureMain 으로 돌아가 새 판을 시작한다.
    ///
    /// 엔티티 회수는 여기서 하지 않는다. 게임을 소유한 <see cref="ProcedureMain"/> 이
    /// OnLeave 에서 정리하므로, 이 프로시저에 진입한 시점에는 이미 비어 있다.
    ///
    /// 재시작을 씬 리로드로 하지 않는 이유: GameFramework 기동 프리팹에
    /// DontDestroyOnLoad 가 없어서 Single 모드 씬 로드가 프레임워크를 통째로
    /// 종료시킨다(= 복구 불가). 프로시저 전이가 유일하게 안전한 재시작 경로다.
    /// </summary>
    public class ProcedureGameOver : ProcedureBase
    {
        public override bool ShouldUseNativeDialog => false;

        protected override void OnEnter(ProcedureOwner procedureOwner)
        {
            base.OnEnter(procedureOwner);

            int remainingEntityCount = countRemainingEntities();

            Log.Info("ProcedureGameOver: Enter. 잔존 엔티티 {0}개. R 키로 재시작.", remainingEntityCount);
        }

        protected override void OnLeave(ProcedureOwner procedureOwner, bool bShutdown)
        {
            closeHud();

            base.OnLeave(procedureOwner, bShutdown);
        }

        /// <summary>
        /// HUD 를 닫는다. <see cref="ProcedureMain"/> 이 진입에서 열고 여기서 닫아 짝이 맞는다.
        /// Main 쪽 OnLeave 에서 닫으면 게임오버 문구가 보이기도 전에 사라진다.
        /// </summary>
        private static void closeHud()
        {
            UIComponent ui = GameEntry.GetComponentOrNull<UIComponent>();
            if (ui == null)
            {
                return;
            }

            closeIfOpen(ui, UITable.HUD_FORM);
            closeIfOpen(ui, UITable.PAUSE_MENU_FORM);
        }

        private static void closeIfOpen(UIComponent ui, string assetName)
        {
            UIForm form = ui.GetUIFormOrNull(assetName);
            if (form == null)
            {
                return;
            }

            ui.CloseUIForm(form);
        }

        protected override void OnUpdate(ProcedureOwner procedureOwner, float elapseSeconds, float realElapseSeconds)
        {
            base.OnUpdate(procedureOwner, elapseSeconds, realElapseSeconds);

            if (!isRestartRequested())
            {
                return;
            }

            ChangeState<ProcedureMain>(procedureOwner);
        }

        /// <summary>재시작 키(R)가 이번 프레임에 눌렸는가.</summary>
        private static bool isRestartRequested()
        {
            // 일시정지 중에는 재시작을 받지 않는다. 메뉴를 띄운 채 R 이 눌리면
            // timeScale 0 인 상태로 새 판이 시작된다.
            if (GamePause.IsPaused)
            {
                return false;
            }

            // 키보드가 연결돼 있지 않으면 Keyboard.current 가 null 이다(패드만 꽂힌 경우 등).
            Keyboard keyboard = Keyboard.current;

            return keyboard != null && keyboard.rKey.wasPressedThisFrame;
        }

        /// <summary>
        /// 회수가 제대로 됐는지 확인용. 0 이 아니면 ProcedureMain.OnLeave 를 의심할 것.
        /// </summary>
        private static int countRemainingEntities()
        {
            // 앱 종료 중이면 컴포넌트가 이미 파괴됐을 수 있다. 그때는 셀 대상도 없다.
            EntityComponent entityComponent = GameEntry.GetComponentOrNull<EntityComponent>();
            if (entityComponent == null)
            {
                return 0;
            }

            return entityComponent.GetAllLoadedEntities().Length;
        }
    }
}
