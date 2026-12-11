using Avalonia.Controls;
using Avalonia.Interactivity;
using System.Collections.Generic;

namespace Ultraudio.Views.Windows;

public partial class HistoryWindow : Window
{
    public HistoryWindow()
    {
        InitializeComponent();
        TxtVersion.Text = "Versión " + AppInfo.VersionDisplay;

        // Lista de versiones (más reciente primero)
        var versions = new List<string>
        {
            "V1.4.0 - Pulido integral de favoritos y marcadores: botón de favoritos reactivo con estado visual dorado en el reproductor principal, persistencia individual para pistas virtuales CUE, acceso rápido con filtro '★ Favoritos' en la lista de reproducción (Ctrl+Shift+B), botón de carga directa de pistas favoritas en la cola y filtro '★ Solo Favoritas' con columna interactiva en la Biblioteca de música.",
            "V1.3.0 - Filtros combinables en la Biblioteca por artista, álbum y género, junto con búsqueda por texto y botón para limpiar filtros. Corrección del layout de la ventana Acerca de y actualización de la documentación.",
            "V1.2.0 - Release: Biblioteca automática con índice SQLite, búsqueda por metadatos, sincronización incremental y monitoreo de carpetas. Añadidos visor de logs persistentes con rotación automática y reporte de errores para GitHub Issues o correo electrónico. Correcciones de integración de la cola y del layout de la ventana de Biblioteca.",
            "V1.1.0 - Selector de modo de salida Bit-Perfect (WASAPI Exclusivo, ASIO en Windows x64, Hog Mode en macOS, ALSA Direct en Linux). Aislamiento y protección nativa por plataforma. Correcciones de Gapless y conmutación de dispositivos en caliente.",
            "V1.0.0 - Lanzamiento oficial v1.0.0 (Release). Integración nativa de teclas multimedia en macOS, Windows y Linux (MPRIS2/playerctl). Nuevas ventanas de Manual de Usuario e Historial de Versiones. Reproducción en RAM, Gapless, CUE sheets, Audio CD, API HTTP remota y visualizador FFT.",
            "V0.9.0 - Pulido masivo: refactorización del código, optimización de rendimiento, robustez antitontos, y estandarización del proyecto.",
            "V0.8.0 - Soporte para M3U8.",
            "V0.7.0 - La aplicación detecta si existe una actualización disponible para descargarla automáticamente.",
            "V0.6.0 - Solución de errores de la interfaz y se agregó soporte de CDs.",
            "V0.5.0 - Interfaz de usuario rediseñada.",
            "V0.4.0 - Reorganización del código (Nunca vio la luz, estaba llena de bugs).",
            "V0.3.0 - Automatizaciones en .sh y .bat para las builds. También se agregaron las librerías BASS.",
            "V0.2.0 - Pulido del código base.",
            "V0.1.0 - Creación del proyecto y código base."
        };

        LstVersions.ItemsSource = versions;
    }

    private void BtnCerrar_Click(object? sender, RoutedEventArgs e)
    {
        Close();
    }
}