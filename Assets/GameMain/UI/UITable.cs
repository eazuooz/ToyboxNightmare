namespace ToyBoxNightmare
{
    /// <summary>
    /// UI 폼의 Addressables 주소와 UI 그룹 이름을 모아 둔다.
    /// <see cref="WeaponTable"/>·<see cref="EnemyTable"/> 와 같은 관례다 —
    /// 문자열을 코드 곳곳에 흩뿌리면 오타가 나도 <c>OpenUIForm</c> 이 조용히 실패한다.
    /// </summary>
    public static class UITable
    {
        /// <summary>
        /// 기본 UI 그룹(깊이 0). HUD 가 들어간다. <c>GameFramework.prefab</c> 의 UIComponent.mUIGroups 에
        /// <b>같은 이름으로 등록돼 있어야 한다.</b> 없으면 OpenUIForm 이 실패한다.
        /// </summary>
        public const string DEFAULT_GROUP = "Default";

        /// <summary>
        /// 위에 겹쳐 뜨는 폼의 UI 그룹(깊이 1). 일시정지 메뉴가 들어간다.
        /// 그룹 깊이가 클수록 위에 그려진다 — <see cref="UIFormBase"/> 가 깊이를 Canvas 순서로 옮긴다.
        /// </summary>
        public const string POPUP_GROUP = "Popup";

        /// <summary>
        /// HUD 폼의 Addressables 주소. Groups 창에 이 문자열로 등록돼 있어야 한다
        /// (CLAUDE.md 의 Addressables 규약 — 주소와 코드 문자열이 정확히 같아야 한다).
        /// </summary>
        public const string HUD_FORM = "HUDForm";

        /// <summary>
        /// 일시정지 폼의 Addressables 주소. <see cref="POPUP_GROUP"/> 에 열어 HUD 위에 그려지게 한다.
        /// </summary>
        public const string PAUSE_MENU_FORM = "PauseMenuForm";
    }
}
