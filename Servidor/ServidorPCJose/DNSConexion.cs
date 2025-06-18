using System;
using System.Collections.Generic;
using System.Linq;
using System.Net.Sockets;
using System.Net;
using System.Text;
using System.Threading.Tasks;
using System.IO;
using System.Threading;


internal class DNSConexion
{
    public static bool stopBroadcasting = false;

    public static async void SendMDNS()
    {

        const int MdnsPort = 5353;
        IPAddress MdnsMulticastAddress = IPAddress.Parse("224.0.0.251");
        const string serviceName = "BIM2XR._server._udp.local";

        using (var udpClient = new UdpClient())
        {
            // Permitir que varios procesos escuchen en el mismo puerto
            udpClient.ExclusiveAddressUse = false;
            var localEP = new IPEndPoint(IPAddress.Any, MdnsPort);
            udpClient.Client.SetSocketOption(SocketOptionLevel.Socket, SocketOptionName.ReuseAddress, true);
            udpClient.Client.Bind(localEP);
            udpClient.JoinMulticastGroup(MdnsMulticastAddress);

            // Construir y enviar la consulta mDNS
            byte[] query = BuildMdnsQuery(serviceName);
            while (!stopBroadcasting)
            {
                await udpClient.SendAsync(query, query.Length, new IPEndPoint(MdnsMulticastAddress, MdnsPort));
                Console.WriteLine($"Consulta mDNS del servicio {serviceName} enviada.");
                await Task.Delay(5000);
            }
            Console.WriteLine($"Difusión mDNS del servicio {serviceName} finalizada.");
        }
    }

    private static byte[] BuildMdnsQuery(string serviceName)
    {
        using (var stream = new MemoryStream())
        using (var writer = new BinaryWriter(stream))
        {
            // Cabecera DNS (12 bytes)
            writer.Write((ushort)0);    // ID (0 para mDNS)
            writer.Write((ushort)0);    // Flags
            writer.Write((ushort)1);    // QDCOUNT: 1 pregunta
            writer.Write((ushort)0);    // ANCOUNT: 0 respuestas
            writer.Write((ushort)0);    // NSCOUNT
            writer.Write((ushort)0);    // ARCOUNT

            // Nombre de consulta (formato DNS)
            foreach (var part in serviceName.Split('.'))
            {
                byte len = (byte)part.Length;
                writer.Write(len);
                writer.Write(Encoding.UTF8.GetBytes(part));
            }
            writer.Write((byte)0); // Terminador del nombre

            // Tipo de consulta: PTR (12) y Clase: IN (1)
            writer.Write((ushort)12); // QTYPE PTR
            writer.Write((ushort)1);  // QCLASS IN

            return stream.ToArray();
        }
    }

    //Envía el mensaje de difusión por el puerto 8889 con la dirección IP de la red en bucle cada dos segundos.
    public static void SendBroadcast()
    {
        try
        {
            UdpClient udpClient = new UdpClient();
            udpClient.EnableBroadcast = true;
            IPEndPoint endPoint = new IPEndPoint(IPAddress.Broadcast, 8889);
            string message = "SERVER_IP:" + GetLocalIPAddress();
            byte[] buffer = Encoding.UTF8.GetBytes(message);

            while (true)
            {
                if (stopBroadcasting)
                {
                    Console.WriteLine("Difusión detenida.");
                    break;
                }

                udpClient.Send(buffer, buffer.Length, endPoint);
                Console.WriteLine("Mensaje de difusión enviado: " + message);
                Thread.Sleep(2000); // Enviar mensaje cada 2 segundos
            }
        }
        catch (Exception ex)
        {
            Console.WriteLine("Error al enviar el mensaje de difusión: " + ex.Message);
        }
    }

    //Obtiene la dirección IP de la red a la que está conectado el PC.
    public static string GetLocalIPAddress()
    {
        var host = Dns.GetHostEntry(Dns.GetHostName());
        foreach (var ip in host.AddressList)
        {
            if (ip.AddressFamily == AddressFamily.InterNetwork)
            {
                return ip.ToString();
            }
        }
        throw new Exception("No network adapters with an IPv4 address in the system!");
    }
}

