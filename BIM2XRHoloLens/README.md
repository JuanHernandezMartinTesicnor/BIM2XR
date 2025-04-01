# BIM2XR: Aplicación para HoloLens 2

Aquí se encuentra el proyecto de Unity de la aplicación BIM2XR para las Microsoft HoloLens 2.

**IMPORTANTE.** Para ejecutar la aplicación, es necesario activar el [Research Mode](https://learn.microsoft.com/en-us/windows/mixed-reality/develop/advanced-concepts/research-mode) en las HoloLens 2.

## Uso

Para poder trabajar sobre este proyecto, hay que cumplir los siguientes requisitos.

- Se necesita la versión **2020.3.28f1** de Unity. Si se usa Unity Hub, al añadir el proyecto nos dirá de descargar esta versión si no está instalada.
- Para poder ejecutar el registro de nubes de puntos, es necesario editar un archivo la primera vez que se realiza un *build* desde Unity.
  
  - Realizar un *build* desde Unity para UWP con *Target Device* HoloLens y arquitectura ARM64. Esto genera una solución de Visual Studio.
  - Modificar el archivo ```(Carpeta de build)/(Nombre del proyecto)/Package.appxmanifest```. Este archivo es un XML.
    
    - Añadir en la sección *Package* la siguiente línea: ```xmlns:rescap="http://schemas.microsoft.com/appx/manifest/foundation/windows10/restrictedcapabilities"```
    - Añadir ```rescap``` dentro de ```IgnorableNamespaces```.
    - Añadir en la sección *Capabilities* la siguiente línea: ```<rescap:Capability Name="perceptionSensorsExperimental" />```.

  Realizando estos cambios se debe obtener secciones parecidas a las siguientes.

  ```xml
  <Package 
    xmlns:mp="http://schemas.microsoft.com/appx/2014/phone/manifest" 
    xmlns:uap="http://schemas.microsoft.com/appx/manifest/uap/windows10" 
    xmlns:uap2="http://schemas.microsoft.com/appx/manifest/uap/windows10/2" 
    xmlns:uap3="http://schemas.microsoft.com/appx/manifest/uap/windows10/3" 
    xmlns:uap4="http://schemas.microsoft.com/appx/manifest/uap/windows10/4" 
    xmlns:iot="http://schemas.microsoft.com/appx/manifest/iot/windows10" 
    xmlns:mobile="http://schemas.microsoft.com/appx/manifest/mobile/windows10" 
    xmlns:rescap="http://schemas.microsoft.com/appx/manifest/foundation/windows10/restrictedcapabilities" 
    IgnorableNamespaces="uap uap2 uap3 uap4 mp mobile iot rescap" 
    xmlns="http://schemas.microsoft.com/appx/manifest/foundation/windows10">
  ```
  ```xml
  <Capabilities>
    <rescap:Capability Name="perceptionSensorsExperimental" />
    <Capability Name="internetClient" />
    <Capability Name="internetClientServer" />
    <Capability Name="privateNetworkClientServer" />
    <uap2:Capability Name="spatialPerception" />
    <DeviceCapability Name="backgroundSpatialPerception"/>
    <DeviceCapability Name="webcam" />
  </Capabilities>
