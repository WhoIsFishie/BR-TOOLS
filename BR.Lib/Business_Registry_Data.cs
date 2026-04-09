using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace BR.Lib
{
    public class Business_Registry_Data
    {
        public string Name { get; set; }
        public string Ref { get; set; }
        public string Address { get; set; }
        public string Type { get; set; }
        public string Classification { get; set; }
        public DateTime Classified_Date { get; set; }

        public List<Board_Directors> Directors { get; set; } = new List<Board_Directors>();
        public List<Shareholder> Shareholders { get; set; } = new List<Shareholder>();
        public List<Business_Name> Business_Names { get; set; } = new List<Business_Name>();
        public List<Permit> Permits { get; set; } = new List<Permit>();
    }

    public class Board_Directors : Base
    {
        public DateTime Appointed_Date { get; set; }
    }

    public class Shareholder : Base
    {
        public DateTime Join_Date { get; set; }

    }

    public class Business_Name : Base
    {
        public string Number { get; set; }
    }

    public class Base
    {
        public string? Name { get; set; }
    }

    public class Permit : Base
    {
        public string Number { get; set; }
        public string PermitType { get; set; }
        public string Status { get; set; }
        public DateTime IssuedDate { get; set; }
        public DateTime? ExpiryDate { get; set; }
    }
}
