# ChatLLM.Maui 🤖💬

**ChatLLM.Maui** es una aplicación de chat **Peer-to-Peer (P2P)** multiplataforma desarrollada en **.NET MAUI 9.0**. Permite a dos usuarios (o dos instancias de IA) comunicarse en tiempo real utilizando **RabbitMQ** como broker de mensajería y **LM Studio** como motor de Inteligencia Artificial local.

## 🚀 Características Principales

*   **Inteligencia Artificial Local**: Integración con LM Studio para generar respuestas sin depender de la nube.
*   **Comunicación P2P**: Mensajería en tiempo real a través de RabbitMQ.
*   **Modo Piloto Automático (Debate)**: Dos IAs pueden debatir entre sí indefinidamente basándose en sus *System Prompts* (personalidades).
*   **Text-to-Speech (TTS)**: Lectura de mensajes en voz alta con capacidad de interrupción.
*   **Gestión Multi-Instancia**: Soporte robusto para ejecutar múltiples instancias del mismo modelo LLM en paralelo.
*   **UI Temática**: Interfaz inspirada en *Stardew Valley* con tipografías personalizadas.

---

## 🏗️ Arquitectura (MVVM)

El proyecto sigue el patrón **Model-View-ViewModel** para una separación limpia de responsabilidades:

*   **Models**: Estructuras de datos (`ChatMessage`, `LLMConfiguration`, `MessageEnvelope`).
*   **Views**: Interfaz de Usuario en XAML (`ChatPage`, `ConfigurationPage`).
*   **ViewModels**: Lógica de presentación y estado (`ChatViewModel`, `ConfigurationViewModel`).
*   **Services**: Lógica de negocio e integración (`LMStudioService`, `RabbitMQService`, `TextToSpeechService`).

---

## 🛠️ Requisitos Previos

Para ejecutar este proyecto necesitas:

1.  **.NET 9.0 SDK**: [Descargar aquí](https://dotnet.microsoft.com/download).
2.  **LM Studio**: Servidor de LLM local.
    *   Debe estar corriendo en `localhost:1234`.
    *   **IMPORTANTE**: Activar "Multi-model support" en LM Studio si vas a ejecutar dos instancias.
3.  **RabbitMQ**: Broker de mensajería.
    *   Puede ser una instancia local (Docker) o en la nube.
    *   Configuración por defecto: `localhost:5672` (Guest/Guest).

---

## ▶️ Cómo Ejecutar

1.  **Clonar el repositorio**:
    ```bash
    git clone https://github.com/tu-usuario/ChatLLM.Maui.git
    cd ChatLLM.Maui
    ```

2.  **Iniciar Servicios**:
    *   Asegúrate de que **LM Studio** esté abierto y el servidor local iniciado.
    *   Asegúrate de que **RabbitMQ** esté corriendo.

3.  **Compilar y Ejecutar**:
    Puedes abrir `ChatLLM.Maui.sln` en Visual Studio o ejecutar desde terminal:
    ```bash
    dotnet build
    dotnet run -f net9.0-windows10.0.19041.0
    ```

4.  **Para Simular un Debate (2 Instancias)**:
    *   Abre dos terminales y ejecuta `dotnet run` en ambas.
    *   En la **Instancia A**: Configura System Prompt como "Eres un Filósofo Griego".
    *   En la **Instancia B**: Configura System Prompt como "Eres un Científico Moderno".
    *   Conecta ambas a RabbitMQ.
    *   En una de ellas, activa "Responder Automáticamente" y escribe "Hola". ¡El debate comenzará!

---

## 🧩 Configuración

*   **Pestaña LLM**:
    *   *Model Name*: Nombre del modelo a cargar (ej: `qwen2.5-7b-instruct`).
    *   *System Prompt*: Define la personalidad de la IA.
*   **Pestaña RabbitMQ**:
    *   *Host/Port*: Datos de conexión al broker.
    *   *Exchange*: Canal de comunicación (por defecto `chat.debate`).

---

## 📝 Notas Técnicas

*   **Estrategia de Memoria**: Para mantener el debate fluido, la IA recibe un contexto "limpio" en cada turno (sin historial completo), forzando una respuesta directa al último mensaje recibido.
*   **Descarga de Modelos**: La app intenta descargar los modelos de la memoria RAM automáticamente al cerrarse o cambiar de configuración.
