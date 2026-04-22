using System;
using System.Collections.Generic;
using System.Linq;
using System.Net;
using System.Text;
using System.Threading.Tasks;

namespace Servidor.ServerRequests
{
    internal class LogRequest
    {
        public static string Run(HttpListenerRequest request)
        {
            string username = request.QueryString["username"];
            string password = request.QueryString["password"];

            Console.WriteLine("Login attempt: " + username + " " + password);

            if (UserManager.IsValidUser(username, password))
            {
                UserManager.Log(username, password);
                return "{ \"status\": \"ok\", \"message\": \"Login successful\" }";
            }

            return "{ \"status\": \"error\", \"message\": \"Invalid username or password\" }";
        }
    }
}
