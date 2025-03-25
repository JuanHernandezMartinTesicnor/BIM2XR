using System;
using System.IO;
using System.Net;
using System.Net.Sockets;
using System.Text;
using System.Threading.Tasks;
using UnityEngine;

public class MdnsReceiver
{
    private const int MdnsPort = 5353;
    private static readonly IPAddress MdnsMulticastAddress = IPAddress.Parse("224.0.0.251");
    private UdpClient udpClient;
    private bool listening = false;

    // Nombre del servicio que esperamos recibir.
    private string expectedServiceName = "BIM2XR._server._udp.local";
    // Variable pública para almacenar la IP del servidor.
    private string serverIPAddress = "";

    public async Task ListenForService(string name)
    {
        expectedServiceName = name;
        try
        {
            udpClient = new UdpClient();
            udpClient.ExclusiveAddressUse = false;
            udpClient.Client.SetSocketOption(SocketOptionLevel.Socket, SocketOptionName.ReuseAddress, true);
            udpClient.Client.Bind(new IPEndPoint(IPAddress.Any, MdnsPort));
            udpClient.JoinMulticastGroup(MdnsMulticastAddress);

            listening = true;
            Debug.Log("Escuchando mDNS en el puerto " + MdnsPort);
            await ListenForMdns();

            udpClient.DropMulticastGroup(MdnsMulticastAddress);
            udpClient.Close();
        }
        catch (Exception ex)
        {
            Debug.LogError("Error al iniciar mDNS receiver: " + ex.Message);
        }
    }

    public string GetServiceIP()
    {
        return serverIPAddress;
    }

    private async Task ListenForMdns()
    {
        try
        {
            while (listening)
            {
                UdpReceiveResult result = await udpClient.ReceiveAsync();
                Debug.Log("Mensaje mDNS recibido desde: " + result.RemoteEndPoint);

                // Verificamos si el mensaje corresponde al servicio esperado.
                if (CheckServiceName(result.Buffer))
                {
                    serverIPAddress = result.RemoteEndPoint.Address.ToString();
                    Debug.Log("Servicio esperado encontrado. IP del servidor: " + serverIPAddress);
                    listening = false;
                }
                else
                {
                    Debug.Log("El mensaje recibido no corresponde al servicio esperado.");
                }
            }
        }
        catch (Exception ex)
        {
            Debug.LogError("Error en el mDNS listener: " + ex.Message);
        }
    }

    // Esta función parsea el paquete mDNS y verifica si en alguna de las respuestas se
    // encuentra el nombre de servicio que esperamos.
    bool CheckServiceName(byte[] buffer)
    {
        try
        {
            using (var stream = new MemoryStream(buffer))
            using (var reader = new BinaryReader(stream))
            {
                // Leer cabecera DNS (12 bytes)
                ushort transactionID = ReadUInt16LittleEndian(reader);
                ushort flags = ReadUInt16LittleEndian(reader);
                ushort questionCount = ReadUInt16LittleEndian(reader);
                ushort answerCount = ReadUInt16LittleEndian(reader);
                // Saltamos NSCount y ARCount (4 bytes)
                reader.ReadUInt16();
                reader.ReadUInt16();

                // Procesar el nombre del servicio de la sección de preguntas
                for (int i = 0; i < questionCount; i++)
                {
                    string name = ReadDnsName(reader, buffer);
                    Debug.Log($"Received service name: {name}");
                    Debug.Log($"Expected service name: {expectedServiceName}");

                    // Si el nombre coincide con el esperado, devolvemos true.
                    if (name.Equals(expectedServiceName, StringComparison.OrdinalIgnoreCase))
                    {
                        return true;
                    }
                }

                // No hace falta continuar leyendo el paquete
            }
        }
        catch (Exception ex)
        {
            Debug.LogError("Error al parsear el mensaje mDNS: " + ex.Message);
        }

        return false;
    }

    // Función auxiliar para leer un entero de 16 bits en big-endian
    private ushort ReadUInt16LittleEndian(BinaryReader reader)
    {
        byte[] bytes = reader.ReadBytes(2);
        return BitConverter.ToUInt16(bytes, 0);
    }

    // Función para leer un nombre DNS desde el stream.
    private string ReadDnsName(BinaryReader reader, byte[] fullBuffer)
    {
        StringBuilder name = new StringBuilder();
        int length = reader.ReadByte();
        while (length != 0)
        {
            // Si es un puntero (dos primeros bits en 1)
            if ((length & 0xC0) == 0xC0)
            {
                byte pointerByte = reader.ReadByte();
                int pointer = ((length & 0x3F) << 8) | pointerByte;
                name.Append(ReadNameFromBytes(fullBuffer, pointer, fullBuffer));
                break;
            }
            else
            {
                byte[] labelBytes = reader.ReadBytes(length);
                string label = Encoding.UTF8.GetString(labelBytes);
                name.Append(label);
                length = reader.ReadByte();
                if (length != 0)
                    name.Append(".");
            }
        }
        return name.ToString();
    }

    // Función auxiliar para leer un nombre DNS a partir de un arreglo de bytes dado un offset.
    private string ReadNameFromBytes(byte[] buffer, int offset, byte[] fullBuffer)
    {
        StringBuilder name = new StringBuilder();
        int currentOffset = offset;
        while (true)
        {
            if (currentOffset >= fullBuffer.Length)
                break;
            int len = fullBuffer[currentOffset];
            if (len == 0)
            {
                currentOffset++;
                break;
            }
            // Manejo de punteros
            if ((len & 0xC0) == 0xC0)
            {
                int pointer = ((len & 0x3F) << 8) | fullBuffer[currentOffset + 1];
                name.Append(ReadNameFromBytes(fullBuffer, pointer, fullBuffer));
                currentOffset += 2;
                break;
            }
            else
            {
                currentOffset++;
                if (currentOffset + len > fullBuffer.Length)
                    break;
                string label = Encoding.UTF8.GetString(fullBuffer, currentOffset, len);
                name.Append(label);
                currentOffset += len;
                if (currentOffset < fullBuffer.Length && fullBuffer[currentOffset] != 0)
                    name.Append(".");
            }
        }
        return name.ToString();
    }
    private void OnApplicationQuit()
    {
        listening = false;
        if (udpClient != null)
        {
            udpClient.DropMulticastGroup(MdnsMulticastAddress);
            udpClient.Close();
        }
    }
}
