namespace Game.Runtime
{
    public enum StationColor
    {
        Red,
        Blue,
        Yellow
    }

    public struct PassengerData
    {
        public StationColor TargetColor;
        public bool IsVIP;
        public float TimeRemaining;

        public PassengerData(StationColor targetColor, bool isVIP = false, float timeLimit = 20f)
        {
            TargetColor = targetColor;
            IsVIP = isVIP;
            TimeRemaining = timeLimit;
        }
    }
}