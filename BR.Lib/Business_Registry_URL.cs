using MongoInterface.Helper;
using System.Runtime.Serialization;

namespace BR.Lib
{
    [BsonCollection("Business_Registry_URL")]
    public class Business_Registry_URL : Document
    {
        public string URL { get; set; }
        public string Name { get; set; }
        public string Permit { get; set; }

        public State Scrap_State { get; set; }
        public long Claimed_Time { get; set; }
    }

    public enum State
    {
        Unclaimed,
        Claimed,
        Finished
    }
}