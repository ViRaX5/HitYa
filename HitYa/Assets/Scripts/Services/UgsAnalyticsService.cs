using UnityEngine;
using Unity.Services.Analytics;

public class UgsAnalyticsService : IAnalyticsService
{
    public void LevelCompleted(int level, bool won, int secs)
    {
        AnalyticsService.Instance.RecordEvent(new LevelCompletedEvent());
    }

    public void UpgradeBought(string id, int price)
    {
        throw new System.NotImplementedException();
    }

    public class LevelCompletedEvent : Unity.Services.Analytics.Event
    {
        public LevelCompletedEvent() : base("level_completed") { }  
        public int LevelIndex { set { SetParameter("level_index", value); } } 
        public string Result { set { SetParameter("result_str", value); } }
        public int TimeSec { set { SetParameter("time_sec", value); } }
    }
}
