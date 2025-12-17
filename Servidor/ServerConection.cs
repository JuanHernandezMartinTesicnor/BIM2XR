using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

using System.Net;
using System.Threading;

namespace Servidor
{
    internal class ServerConection
    {
        public static void StartHandshakeServer()
        {
            HttpListener listener = new HttpListener();

            // Escucha en TODOS los interfaces
            listener.Prefixes.Add("http://+:8080/");
            listener.Start();

            Console.WriteLine("BIM2XR ONLINE SERVER STARTED");
            Console.WriteLine("Handshake server listening on port 8080");
            Console.ReadLine();

            while (true)
            {
                HttpListenerContext context = listener.GetContext(); // bloqueante
                ThreadPool.QueueUserWorkItem(_ => HandleHandshakeRequest(context));
            }
        }

        static void HandleHandshakeRequest(HttpListenerContext context)
        {
            try
            {
                if (context.Request.HttpMethod != "GET" ||
                    context.Request.Url.AbsolutePath != "/handshake")
                {
                    context.Response.StatusCode = 404;
                    context.Response.Close();
                    return;
                }

                string jsonResponse =
                    "{ \"status\": \"ok\", \"server\": \"BIM2XR\", \"version\": \"1.0\" }";

                byte[] buffer = Encoding.UTF8.GetBytes(jsonResponse);

                context.Response.ContentType = "application/json";
                context.Response.ContentLength64 = buffer.Length;
                context.Response.StatusCode = 200;

                context.Response.OutputStream.Write(buffer, 0, buffer.Length);
                Console.WriteLine("Handshake request served");
            }
            catch (Exception ex)
            {
                Console.WriteLine("Handshake error: " + ex.Message);
            }
            finally
            {
                context.Response.OutputStream.Close();
            }
        }
    }
}
