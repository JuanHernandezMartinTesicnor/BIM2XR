using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace Servidor.ServerRequests
{
    internal class HandShakeRequest
    {
        public static String Run()
        {
            return "{ \"status\": \"ok\", \"server\": \"BIM2XR\", \"version\": \"1.0\" }";
        }
    }
}
