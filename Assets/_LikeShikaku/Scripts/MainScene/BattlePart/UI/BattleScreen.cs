using Core.UI;

namespace MainScene.BattlePart.UI
{
    public sealed class BattleScreenID : ScreenID<BattleScreenID, BattleScreen>
    {
        public override ScreenType GetScreenType() => ScreenType.FullScreen;

        public override string GetPrefabPath() => "Assets/_LikeShikaku/Content/MainScene/BattlePart/Prefabs/BattleHUD.prefab";
    }

    public sealed class BattleScreen : ScreenController
    {
        public override void OnOpen(object data)
        {
            var mode = (MainSceneGameMode)data;
            mode.AttachHUD(GetRoot().GetComponent<BattleHUD>());
        }

        protected override void OnClose()
        {
            GetRoot().GetComponent<BattleHUD>().Unbind();
        }
    }
}
