namespace CyberInvasion
{
    /// <summary>岔路目前的狀態。</summary>
    public enum RoutePhase
    {
        /// <summary>前一區還沒清光，或這一場不開放岔路。</summary>
        Closed,

        /// <summary>兩條路都可以走。</summary>
        Open,

        /// <summary>走了岔路，原本那一區關閉。</summary>
        Taken,

        /// <summary>走了一般路線，岔路關閉。</summary>
        Skipped
    }
}
