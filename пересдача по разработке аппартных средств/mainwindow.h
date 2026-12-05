#pragma once

#include <QMainWindow>
#include <QJsonArray>
#include <QJsonObject>
#include <QNetworkAccessManager>
#include <QMap>

class QComboBox;
class QCompleter;
class QPushButton;
class QTextBrowser;
class QLabel;
class QNetworkReply;
class QStringListModel;
class QTimer;

class MainWindow : public QMainWindow
{
    Q_OBJECT

public:
    explicit MainWindow(QWidget *parent = nullptr);

private:
    void setupUi();
    QString selectedCity() const;
    bool checkApiKey();

    void loadWeather();
    void searchCities();
    void handleCitySearch(QNetworkReply *reply, const QString &query);
    void requestCurrentWeather(const QString &city);
    void requestForecast(const QString &city);

    void handleCurrentWeather(QNetworkReply *reply, const QString &city);
    void handleForecast(QNetworkReply *reply, const QString &city);
    void updateForecastDays();
    void updateSelectedDay();
    void updateSelectedHour();
    void renderDashboard();

    QString weatherDescription(const QJsonObject &item) const;
    QString formatTemperature(double value) const;

    QNetworkAccessManager network;

    QComboBox *cityCombo = nullptr;
    QCompleter *cityCompleter = nullptr;
    QStringListModel *citySuggestionsModel = nullptr;
    QTimer *citySearchTimer = nullptr;
    QPushButton *loadButton = nullptr;
    QComboBox *dayCombo = nullptr;
    QComboBox *hourCombo = nullptr;
    QTextBrowser *weatherView = nullptr;
    QLabel *statusLabel = nullptr;

    QJsonArray forecastItems;
    QJsonObject currentWeather;
    QJsonObject selectedCityLocation;
    QMap<QString, QJsonObject> citySearchResults;
    QString selectedGeoDisplay;
    QString forecastCity;
};
