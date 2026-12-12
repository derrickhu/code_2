using Gp.PublishSdk;

namespace Liangshan
{
    /// <summary>
    /// 云上的游戏标识。gameKey 用 biehuang，CDN 目录、云函数和存档集合都按这个键分开，不和营救宋江的 songjiang 混。
    /// 云函数目录、网关路径、GAME_KEY 环境变量三处都是 biehuang。
    /// </summary>
    public static class CloudConfig
    {
        public const string GameKey = "biehuang";
        public const string GameName = "宋江别慌张";
        public const string AppId = "wxde332003e4d0ef23";
        /// <summary>兜底通用激励视频广告位 ID；分模块精细广告位请填写在 Ads.cs 的 AdUnits 中。</summary>
        public const string RewardedAdUnitId = "";
        /// <summary>云存储上的按需资源，和别的游戏同一个桶。曲子在 biehuang/StreamingAssets/Music，用到哪首下哪首。</summary>
        public const string AssetCdn = "https://726f-rosa-env-d7grf78r5dbd37323-1414200063.tcb.qcloud.la/" + GameKey;

        // 统一引用 com.gp.publish-sdk 的合法主域名（*.service.tcloudbase.com）与兜底备域名，零硬编码。
        public const string BaseUrl = PublishSdkConfig.DefaultCloudBaseOrigin;
        public const string AltUrl = PublishSdkConfig.FallbackCloudBaseOrigin;
        const string Prefix = "/" + GameKey + "-api";

        public const string LoginPath = Prefix + "/login";
        public const string PullPath = Prefix + "/save/pull";
        public const string PushPath = Prefix + "/save/push";
        public const string RankSubmitPath = Prefix + "/rank/submit";
        public const string RankListPath = Prefix + "/rank/list";
        public const string RankLikePath = Prefix + "/rank/like";
        public const string AvatarPath = Prefix + "/avatar";
        public const string GameClubSyncPath = Prefix + "/gameclub/sync";
        public const string SocialAssistPublishPath = Prefix + "/social/assist/publish";
        public const string SocialAssistListPath = Prefix + "/social/assist/list";
        public const string SocialAssistBorrowPath = Prefix + "/social/assist/borrow";
        public const string SocialDividendClaimPath = Prefix + "/social/dividend/claim";
        public const string SocialSquadStatePath = Prefix + "/social/squad/state";
        public const string SocialSquadCreatePath = Prefix + "/social/squad/create";
        public const string SocialSquadJoinPath = Prefix + "/social/squad/join";
        public const string SocialSquadLeavePath = Prefix + "/social/squad/leave";
        public const string SocialSquadProgressPath = Prefix + "/social/squad/progress";

        /// <summary>
        /// 经分「通用游戏管理」纯旁路客户端接口路径（统一由 com.gp.publish-sdk 的 PublishSdkConfig 维护单一真相源）。
        /// </summary>
        public const string ManageConfigPath = PublishSdkConfig.ManageConfigPath;
        public const string ManageConfigUrl = BaseUrl + ManageConfigPath;
        public const string ManageClaimCodePath = PublishSdkConfig.ManageClaimCodePath;
        public const string ManageClaimCodeUrl = BaseUrl + ManageClaimCodePath;
        public const int ManageTimeoutSec = 6;

        public const int RequestTimeoutSec = 10;
        public const int SchemaVersion = 1;

        public const string TokenKey = GameKey + "_token";
        public const string AnonKey = GameKey + "_anon_id";
        public const string SyncMetaKey = GameKey + "_cloud_meta";
        public const string ManageIdentityKey = GameKey + "_manage_identity";

        public const float StartupTimeout = 6f;
        public const float Debounce = 1.5f;
        public const float BaseDelay = 1.5f;
        public const float MaxBackoff = 30f;
        public const int MaxFail = 5;
        public const float RetryInterval = 60f;
    }
}
