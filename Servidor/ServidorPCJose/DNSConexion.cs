using System;
using System.Collections.Generic;
using System.Linq;
using System.Net.Sockets;
using System.Net;
using System.Text;
using System.Threading;
using System.Threading.Tasks;
using System.IO;
using System.Security.Cryptography.X509Certificates;
using System.Globalization;
using System.Reflection;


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

    public static void SendInt(TcpListener server, int intToSend)
    {
        TcpClient client = server.AcceptTcpClient();
        try
        {
            NetworkStream stream = client.GetStream();

            // Enviar filas y columnas primero (cada uno como un int = 4 bytes)
            byte[] sizeBuffer = new byte[4]; // 1 int32 = 4 bytes
            Buffer.BlockCopy(BitConverter.GetBytes(intToSend), 0, sizeBuffer, 0, 4);
            stream.Write(sizeBuffer, 0, sizeBuffer.Length);
            stream.Flush();
        }
        catch (Exception ex)
        {
            Console.WriteLine($"Error al enviar datos: {ex.Message}");
        }
        client.Close();
    }

    public static void SendDouble(TcpListener server, double doubleToSend)
    {
        TcpClient client = server.AcceptTcpClient();
        try
        {
            NetworkStream stream = client.GetStream();

            // Un double ocupa 8 bytes (IEEE 754 de doble precisión)
            byte[] doubleBuffer = new byte[8];
            Buffer.BlockCopy(BitConverter.GetBytes(doubleToSend), 0, doubleBuffer, 0, 8);
            stream.Write(doubleBuffer, 0, doubleBuffer.Length);
            stream.Flush();
        }
        catch (Exception ex)
        {
            Console.WriteLine($"Error al enviar double: {ex.Message}");
        }
        client.Close();
    }

    public static void SendString(TcpListener server, string stringToSend)
    {
        TcpClient client = server.AcceptTcpClient();
        try
        {
            NetworkStream stream = client.GetStream();

            // Convertir el string a bytes
            byte[] stringBytes = System.Text.Encoding.UTF8.GetBytes(stringToSend);
            int length = stringBytes.Length;

            // Enviar la longitud del string primero (int = 4 bytes)
            byte[] lengthBuffer = BitConverter.GetBytes(length);
            stream.Write(lengthBuffer, 0, lengthBuffer.Length);

            // Enviar los datos del string
            stream.Write(stringBytes, 0, stringBytes.Length);
            stream.Flush();

        }
        catch (Exception ex)
        {
            Console.WriteLine($"Error al enviar string: {ex.Message}");
        }
        client.Close();
    }

}

