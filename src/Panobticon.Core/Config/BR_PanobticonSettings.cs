namespace Panobticon.Core
{
    /// <summary>
    /// 공통 물리 파라미터 6개를 묶은 데이터 클래스.
    /// Settings 컴포넌트가 생성해 다른 컴포넌트에 전달한다.
    /// </summary>
    public class BR_PanobticonSettings
    {
        public double Range     = 30.0;
        public double Beta      = 1.5;
        public double FOV       = 120.0;
        public double ObsSize   = 1.0;
        public double Alpha     = 0.5;
        public double Threshold = 0.05;

        public static readonly BR_PanobticonSettings Default = new BR_PanobticonSettings();
    }
}
