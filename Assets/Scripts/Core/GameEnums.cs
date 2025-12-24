namespace SmileorDie.Core
{
    public enum GamePhase
    {
        Morning,        // 아침
        MorningWork,    // 오전 근무
        Lunch,          // 점심
        AfternoonWork,  // 오후 근무
        Settlement,     // 정산
        Leisure,        // 여가활동 선택
        Sleep           // 수면
    }

    public enum CustomerState
    {
        Entering,       // 출입문으로 진입 중
        MovingToKiosk,  // 키오스크로 이동 중
        WaitingInLine,  // 키오스크 줄 대기
        Ordering,       // 주문 중
        MovingToTable,  // 테이블로 이동 중
        WaitingForDrink,// 음료 대기 중 (인내심 게이지 시작)
        Drinking,       // 음료 소비 중
        Leaving         // 퇴장 중
    }

    public enum CustomerType
    {
        Normal,         // 일반 손님 (주황색)
        Difficult       // 진상 손님 (빨간색)
    }

    public enum ItemType
    {
        None,
        EmptyCup,       // 빈 컵
        CupInProgress,  // 제조 중인 컵
        CompletedDrink, // 완성된 음료
        DirtyCup        // 더러운 컵 (회수용)
    }

    public enum DrinkType
    {
        Americano
    }

    public enum LeisureType
    {
        Movie,          // 영화 감상
        Game,           // 게임하기
        Eating          // 외식하기
    }

    public enum InteractableType
    {
        CupStorage,     // 컵 보관대
        CoffeeMachine,  // 커피머신
        Sink,           // 싱크대
        Table,          // 테이블
        Kiosk,          // 키오스크
        Door            // 문
    }
}
