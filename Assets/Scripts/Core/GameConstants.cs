namespace SmileorDie.Core
{
    public static class GameConstants
    {
        // 게임 기간
        public const int TotalDays = 10;
        public const int TargetMoney = 1000000; // 100만원
        public const int DailyWage = 100000;    // 10만원

        // 근무 시간 (초)
        public const float WorkDurationSeconds = 180f; // 3분

        // 멘탈 게이지
        public const float MaxMental = 100f;
        public const float MentalDecreasePerSecond = 1f; // 스마일 중 초당 감소
        public const float MentalRecoveryOnSleep = 40f;
        public const float MentalRecoveryBonusFromEating = 20f;

        // 스마일 게이지
        public const float MaxSmile = 100f;
        public const float SmileDecreasePerSecond = 10f; // 스마일 중 초당 감소
        public const float MinSmileRecoveryPerSecond = 1f; // 멘탈 0일 때 최소 회복

        // 손님 인내심
        public const float MinPatienceTime = 12f;
        public const float MaxPatienceTime = 16f;
        public const float PatienceMultiplierWithSmile = 0.5f; // 스마일 시 감소 속도
        public const float PatienceMultiplierWithDirtyCup = 2f; // 빈 컵 있을 때 감소 속도

        // 손님 스폰
        public const float MinSpawnInterval = 5f;
        public const float MaxSpawnInterval = 10f;
        public const int MaxCustomers = 3;

        // 키오스크 주문 시간
        public const float MinOrderTime = 5f;
        public const float MaxOrderTime = 10f;

        // 음료 소비 시간
        public const float MinDrinkTime = 15f;
        public const float MaxDrinkTime = 20f;

        // 설거지 시간
        public const float DishwashingTime = 3f;

        // 미소 판정 범위 (타일)
        public const float SmileEffectRange = 2f;

        // 컴플레인
        public const int MaxDailyComplaints = 3;
        public const int MaxTotalComplaints = 10;

        // 여가활동 비용
        public const int MovieCost = 50000;     // 5만원
        public const int GameCost = 30000;      // 3만원
        public const int EatingCost = 20000;    // 2만원

        // 여가활동 효과
        public const float MovieMentalDecreaseReduction = 0.1f; // 멘탈 감소율 -0.1
        public const float GameMentalMaxIncrease = 10f;         // 멘탈 최대치 +10

        // 맵 크기
        public const int MapWidth = 16;
        public const int MapHeight = 9;

        // 플레이어 이동 속도
        public const float PlayerMoveSpeed = 5f;

        // 손님 이동 속도
        public const float CustomerMoveSpeed = 3f;
    }
}
