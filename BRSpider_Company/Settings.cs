using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace BRSpider2
{
    public class Settings
    {
        public string BotToken { get; set; }
        public string ChatID { get; set; }
        public string NickName { get; set; }
        public string Start { get; set; }
        public string End { get; set; }
        public double Delay = 0.5;
    }
}
