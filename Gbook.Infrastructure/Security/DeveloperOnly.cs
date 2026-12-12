using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace Gbook.Infrastructure.Security
{
    [AttributeUsage(AttributeTargets.Field)]
    public class DeveloperOnlyAttribute : Attribute
    {

    }
}
