namespace TheLastCommander
{
    /// <summary>
    /// 전투 씬 로딩 게이트.
    /// 셋업 완료 전까지 로딩을 유지하고, 페이드아웃이 끝난 뒤에야 웨이브/전투를 시작한다.
    /// </summary>
    public static class BattleSceneLoadGate
    {
        public static bool IsArmed { get; private set; }
        public static bool IsSetupReady { get; private set; }
        public static bool IsRevealed { get; private set; }

        public static void Arm()
        {
            IsArmed = true;
            IsSetupReady = false;
            IsRevealed = false;
        }

        /// <summary>스쿼드·성벽·지휘관 등 셋업 완료. 웨이브는 아직 시작하지 않음.</summary>
        public static void NotifySetupReady()
        {
            IsSetupReady = true;
        }

        /// <summary>로딩 페이드아웃이 끝난 뒤 호출. 이후 웨이브 시작 허용.</summary>
        public static void NotifyRevealed()
        {
            IsRevealed = true;
        }

        public static void Disarm()
        {
            IsArmed = false;
            IsSetupReady = false;
            // IsRevealed는 다음 Arm까지 유지해, 대기 중인 코루틴이 확실히 빠져나가게 한다.
        }
    }
}
