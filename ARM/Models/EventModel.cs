using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace ARM.Models
{
    public class EventModel
    {
        public long Event { get; set; }
        public string Type { get; set; }
        public string Post { get; set; }
        public string Time { get; set; }
        public string Arg1 { get; set; }
        public string Arg2 { get; set; }
        public string Job64 { get; set; }
        public string BegTotalW { get; set; }
        public string FromBUI { get; set; }       
    }



}

