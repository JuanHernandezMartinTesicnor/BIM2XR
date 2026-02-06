using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Text.Json;
using System.Threading.Tasks;

namespace Servidor
{
    public class User
    {
        public string username { get; set; }
        public string password { get; set; }
        public List<string> projetsWithAcces { get; set; }
    }

    public class UserFile
    {
        public List<User> users { get; set; }
    }


    internal class UserManager
    {
        static public List<User> users = new List<User>();
        static public User currentUser = null;
        static public bool isLoggedIn = false;

        public static bool IsValidUser(String username, String password)
        {
            for (int i = 0; i < users.Count; i++)
            {
                if (users[i].username.Equals(username) && users[i].password.Equals(password))
                {
                    return true;
                }
            }
            return false;
        }

        public static bool Log(String username, String password)
        {
            for (int i = 0; i < users.Count; i++)
            {
                if (users[i].username.Equals(username) && users[i].password.Equals(password))
                {
                    currentUser = users[i];
                    return true;
                }
            }
            return false;
        }



        public static void ReadUsersFromJson(string pathToUserData)
        {
            try
            {
                if (!File.Exists(pathToUserData))
                {
                    Console.WriteLine("Users.json not found: " + pathToUserData);
                    users = new List<User>();
                    return;
                }
                string json = File.ReadAllText(pathToUserData);
                UserFile userFile = JsonSerializer.Deserialize<UserFile>(json);
                users = userFile?.users ?? new List<User>();
            }
            catch (Exception ex)
            {
                Console.WriteLine("Error reading Users.json: " + ex.Message);
                users = new List<User>();
            }
        }

        public static void ShowUsers()
        {
            for (int i = 0; i < users.Count; i++)
            {
                Console.WriteLine("User: " + users[i].username + " Password: " + users[i].password);
                for (int j = 0; j < users[i].projetsWithAcces.Count; j++)
                {
                    Console.WriteLine("Project with access: " + users[i].projetsWithAcces[j]);
                }
                Console.WriteLine();
            }
        }

        public void logOut()
        {
            currentUser = null;
            isLoggedIn = false;
        }

        public static List<string> FilterProjectList(List<string> projectList)
        {
            if (currentUser == null)
            {
                return new List<string>();
            }

            if( currentUser.username == "admin")
            {
                return projectList;
            }

            return currentUser.projetsWithAcces;
        }
    }
}
