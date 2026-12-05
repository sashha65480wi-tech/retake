#include "mainwindow.h"

#include <QApplication>

int main(int argc, char *argv[])
{
    QApplication app(argc, argv);
    QApplication::setApplicationName("WeatherQt");
    QApplication::setOrganizationName("WeatherQt");

    MainWindow window;
    window.show();

    return app.exec();
}
