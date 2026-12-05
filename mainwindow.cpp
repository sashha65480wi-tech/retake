#include "mainwindow.h"
#include "config.h"

#include <QComboBox>
#include <QCompleter>
#include <QDateTime>
#include <QFrame>
#include <QHBoxLayout>
#include <QJsonArray>
#include <QJsonDocument>
#include <QJsonObject>
#include <QLabel>
#include <QLocale>
#include <QLineEdit>
#include <QMessageBox>
#include <QNetworkReply>
#include <QNetworkRequest>
#include <QPushButton>
#include <QTextBrowser>
#include <QUrl>
#include <QUrlQuery>
#include <QVBoxLayout>
#include <QWidget>
#include <QSet>
#include <QStringListModel>
#include <QTimer>
#include <QMap>

namespace {
const QString ApiBase = QStringLiteral("https://api.openweathermap.org/data/2.5");
}

MainWindow::MainWindow(QWidget *parent)
    : QMainWindow(parent)
{
    setupUi();
    setWindowTitle("Погода — WeatherQt");
    resize(900, 680);
}

void MainWindow::setupUi()
{
    auto *central = new QWidget(this);
    central->setObjectName("appBackground");
    auto *outerLayout = new QVBoxLayout(central);
    outerLayout->setContentsMargins(24, 18, 24, 18);

    auto *shell = new QFrame();
    shell->setObjectName("appShell");
    auto *shellLayout = new QVBoxLayout(shell);
    shellLayout->setContentsMargins(0, 0, 0, 0);
    shellLayout->setSpacing(0);

    auto *header = new QFrame();
    header->setObjectName("appHeader");
    auto *headerLayout = new QHBoxLayout(header);
    headerLayout->setContentsMargins(22, 12, 20, 12);
    auto *brandDot = new QLabel("●");
    brandDot->setObjectName("brandDot");
    auto *brand = new QLabel("WeatherQt");
    brand->setObjectName("brand");
    auto *headerTag = new QLabel("DESKTOP WEATHER");
    headerTag->setObjectName("headerTag");
    headerLayout->addWidget(brandDot);
    headerLayout->addWidget(brand);
    headerLayout->addStretch();
    headerLayout->addWidget(headerTag);
    shellLayout->addWidget(header);

    auto *content = new QWidget();
    content->setObjectName("content");
    auto *root = new QVBoxLayout(content);
    root->setContentsMargins(34, 20, 34, 20);
    root->setSpacing(12);

    auto *heading = new QLabel("Погода в вашем городе");
    heading->setObjectName("heading");
    auto *subtitle = new QLabel("Выберите город и посмотрите актуальные погодные условия");
    subtitle->setObjectName("subtitle");
    root->addWidget(heading);
    root->addWidget(subtitle);

    auto *controls = new QHBoxLayout();
    controls->setSpacing(14);

    auto *cityControl = new QFrame();
    cityControl->setObjectName("controlCard");
    auto *cityLayout = new QVBoxLayout(cityControl);
    cityLayout->setContentsMargins(14, 10, 14, 10);
    cityLayout->setSpacing(4);
    auto *cityLabel = new QLabel("Город");
    cityLabel->setObjectName("controlLabel");
    cityCombo = new QComboBox();
    cityCombo->setEditable(true);
    cityCombo->addItems({"Москва", "Санкт-Петербург", "Новосибирск"});
    cityCombo->setCurrentText("Москва");
    cityCombo->setMinimumWidth(180);
    cityCombo->setInsertPolicy(QComboBox::NoInsert);
    cityCombo->lineEdit()->setPlaceholderText("Начните вводить название города");
    citySuggestionsModel = new QStringListModel(this);
    cityCompleter = new QCompleter(citySuggestionsModel, this);
    cityCompleter->setCaseSensitivity(Qt::CaseInsensitive);
    cityCompleter->setCompletionMode(QCompleter::PopupCompletion);
    cityCombo->lineEdit()->setCompleter(cityCompleter);
    citySearchTimer = new QTimer(this);
    citySearchTimer->setSingleShot(true);
    citySearchTimer->setInterval(350);
    cityLayout->addWidget(cityLabel);
    cityLayout->addWidget(cityCombo);

    loadButton = new QPushButton("Обновить погоду");
    loadButton->setObjectName("primaryButton");
    loadButton->setMinimumHeight(58);

    auto *forecastControl = new QFrame();
    forecastControl->setObjectName("controlCard");
    auto *forecastLayout = new QVBoxLayout(forecastControl);
    forecastLayout->setContentsMargins(14, 8, 14, 8);
    forecastLayout->setSpacing(2);
    auto *forecastLabel = new QLabel("Прогноз · день и время");
    forecastLabel->setObjectName("controlLabel");
    auto *forecastSelectors = new QHBoxLayout();
    forecastSelectors->setSpacing(8);
    dayCombo = new QComboBox();
    dayCombo->setMinimumWidth(125);
    hourCombo = new QComboBox();
    hourCombo->setMinimumWidth(100);
    forecastSelectors->addWidget(dayCombo, 1);
    forecastSelectors->addWidget(hourCombo, 1);
    forecastLayout->addWidget(forecastLabel);
    forecastLayout->addLayout(forecastSelectors);

    controls->addWidget(cityControl, 1);
    controls->addWidget(loadButton);
    controls->addWidget(forecastControl, 2);
    root->addLayout(controls);

    weatherView = new QTextBrowser();
    weatherView->setObjectName("weatherView");
    weatherView->setOpenExternalLinks(false);
    weatherView->setFrameShape(QFrame::NoFrame);
    weatherView->setHtml("<div style='color:#aab8ca;padding:8px'>"
                         "<h2>Добро пожаловать!</h2>"
                         "<p>Выберите город и нажмите «Обновить погоду».</p></div>");
    root->addWidget(weatherView, 1);

    statusLabel = new QLabel("Готово");
    statusLabel->setObjectName("status");
    root->addWidget(statusLabel);
    shellLayout->addWidget(content, 1);
    outerLayout->addWidget(shell);
    setCentralWidget(central);

    setStyleSheet(R"(
        QMainWindow, QWidget#appBackground { background: #0b1423; color: #edf3fb; font-family: "Segoe UI"; font-size: 14px; }
        QFrame#appShell { background: #101c2e; border: 1px solid #2c405a; border-radius: 20px; }
        QFrame#appHeader { background: #192940; border: 0; border-top-left-radius: 19px; border-top-right-radius: 19px; }
        QLabel#brandDot { color: #59c7f5; font-size: 20px; }
        QLabel#brand { color: #f3f6fc; font-size: 21px; font-weight: 800; }
        QLabel#headerTag { color: #8fa9c8; font-size: 10px; font-weight: 700; }
        QWidget#content { background: #101c2e; }
        QLabel#heading { color: #f2f5fc; font-size: 27px; font-weight: 800; }
        QLabel#subtitle { color: #91a8c4; font-size: 13px; }
        QFrame#controlCard { background: #1b2c45; border: 1px solid #3b5879; border-radius: 12px; }
        QLabel#controlLabel { color: #89a1bf; font-size: 11px; }
        QComboBox { background: transparent; border: 0; color: #f1f5fc; font-size: 14px; font-weight: 700; padding: 2px 0; }
        QComboBox QAbstractItemView { background: #1b2c45; color: #f1f5fc; selection-background-color: #315b91; }
        QComboBox QLineEdit { background: transparent; color: #f1f5fc; border: 0; padding: 2px 0; selection-background-color: #315b91; }
        QCompleter QAbstractItemView { background: #1b2c45; color: #f1f5fc; border: 1px solid #3b5879; selection-background-color: #315b91; padding: 4px; }
        QPushButton { background: #3478d4; color: white; border: 0; border-radius: 10px; padding: 10px 15px; font-weight: 700; }
        QPushButton:hover { background: #438ce9; }
        QPushButton:disabled { background: #34445b; color: #94a4b9; }
        QTextBrowser#weatherView { background: transparent; border: 0; padding: 0; }
        QLabel#status { color: #8fa2ba; font-size: 11px; }
    )");

    connect(loadButton, &QPushButton::clicked, this, &MainWindow::loadWeather);
    connect(dayCombo, &QComboBox::currentIndexChanged, this, [this](int) {
        updateSelectedDay();
    });
    connect(hourCombo, &QComboBox::currentIndexChanged, this, [this](int) {
        updateSelectedHour();
    });
    connect(cityCombo->lineEdit(), &QLineEdit::textEdited, this, [this](const QString &text) {
        selectedCityLocation = {};
        selectedGeoDisplay.clear();
        citySearchTimer->stop();
        citySuggestionsModel->setStringList({});
        if (text.trimmed().size() >= 2)
            citySearchTimer->start();
    });
    connect(citySearchTimer, &QTimer::timeout, this, &MainWindow::searchCities);
    connect(cityCompleter, QOverload<const QString &>::of(&QCompleter::activated),
            this, [this](const QString &suggestion) {
        const auto location = citySearchResults.constFind(suggestion);
        if (location == citySearchResults.cend())
            return;

        cityCombo->setEditText(suggestion);
        selectedCityLocation = location.value();
        selectedGeoDisplay = suggestion;
        statusLabel->setText("Выбран город: " + suggestion);
    });
    connect(cityCombo->lineEdit(), &QLineEdit::returnPressed, this, &MainWindow::loadWeather);
}

QString MainWindow::selectedCity() const
{
    return cityCombo->currentText().trimmed();
}

bool MainWindow::checkApiKey()
{
    const QString key = QString::fromUtf8(OPENWEATHER_API_KEY).trimmed();

    if (!key.isEmpty() &&
        key != QStringLiteral("PASTE_YOUR_OPENWEATHERMAP_API_KEY_HERE")) {
        return true;
    }

    QMessageBox::warning(this, "Не указан API-ключ",
                         "Откройте файл config.h и вставьте свой API-ключ "
                         "OpenWeatherMap в OPENWEATHER_API_KEY.");
    return false;
}

void MainWindow::loadWeather()
{
    if (!checkApiKey())
        return;

    const QString city = selectedCity();
    if (city.isEmpty()) {
        QMessageBox::warning(this, "Город не указан", "Введите название города.");
        return;
    }

    forecastItems = {};
    currentWeather = {};
    forecastCity = city;
    dayCombo->clear();
    hourCombo->clear();
    weatherView->setHtml("<div style='color:#aab8ca;padding:8px'>Загружаю погоду для " +
                         city.toHtmlEscaped() + "...</div>");
    statusLabel->setText("Загружаю погоду для " + city + "...");
    loadButton->setEnabled(false);

    requestCurrentWeather(city);
    requestForecast(city);
}

void MainWindow::searchCities()
{
    const QString queryText = cityCombo->currentText().trimmed();
    if (queryText.size() < 2 || !checkApiKey())
        return;

    QUrl url(QStringLiteral("https://api.openweathermap.org/geo/1.0/direct"));
    QUrlQuery query;
    query.addQueryItem("q", queryText);
    query.addQueryItem("limit", "7");
    query.addQueryItem("appid", QString::fromUtf8(OPENWEATHER_API_KEY).trimmed());
    url.setQuery(query);

    auto *reply = network.get(QNetworkRequest(url));
    connect(reply, &QNetworkReply::finished, this, [this, reply, queryText]() {
        handleCitySearch(reply, queryText);
    });
}

void MainWindow::handleCitySearch(QNetworkReply *reply, const QString &query)
{
    const auto networkError = reply->error();
    const QByteArray body = reply->readAll();
    const QString errorText = reply->errorString();
    reply->deleteLater();

    if (cityCombo->currentText().trimmed().compare(query, Qt::CaseInsensitive) != 0)
        return;

    if (networkError != QNetworkReply::NoError) {
        statusLabel->setText("Не удалось найти города: " + errorText);
        return;
    }

    const QJsonArray results = QJsonDocument::fromJson(body).array();
    QStringList suggestions;
    citySearchResults.clear();
    for (const QJsonValue &value : results) {
        const QJsonObject location = value.toObject();
        const QString name = location.value("name").toString().trimmed();
        const QString state = location.value("state").toString().trimmed();
        const QString country = location.value("country").toString().trimmed();
        if (name.isEmpty() || !location.contains("lat") || !location.contains("lon"))
            continue;

        QStringList parts{name};
        if (!state.isEmpty())
            parts.append(state);
        if (!country.isEmpty())
            parts.append(country);
        const QString display = parts.join(QStringLiteral(", "));
        if (citySearchResults.contains(display))
            continue;
        citySearchResults.insert(display, location);
        suggestions.append(display);
    }

    citySuggestionsModel->setStringList(suggestions);
    if (suggestions.isEmpty()) {
        statusLabel->setText("Города по запросу «" + query + "» не найдены");
        return;
    }

    cityCompleter->complete();
}

void MainWindow::requestCurrentWeather(const QString &city)
{
    QUrl url(ApiBase + "/weather");
    QUrlQuery query;
    if (selectedGeoDisplay == city && !selectedCityLocation.isEmpty()) {
        query.addQueryItem("lat", QString::number(selectedCityLocation.value("lat").toDouble(), 'g', 12));
        query.addQueryItem("lon", QString::number(selectedCityLocation.value("lon").toDouble(), 'g', 12));
    } else {
        query.addQueryItem("q", city);
    }
    query.addQueryItem("appid", QString::fromUtf8(OPENWEATHER_API_KEY).trimmed());
    query.addQueryItem("units", "metric");
    query.addQueryItem("lang", "ru");
    url.setQuery(query);

    auto *reply = network.get(QNetworkRequest(url));
    connect(reply, &QNetworkReply::finished, this, [this, reply, city]() {
        handleCurrentWeather(reply, city);
    });
}

void MainWindow::requestForecast(const QString &city)
{
    QUrl url(ApiBase + "/forecast");
    QUrlQuery query;
    if (selectedGeoDisplay == city && !selectedCityLocation.isEmpty()) {
        query.addQueryItem("lat", QString::number(selectedCityLocation.value("lat").toDouble(), 'g', 12));
        query.addQueryItem("lon", QString::number(selectedCityLocation.value("lon").toDouble(), 'g', 12));
    } else {
        query.addQueryItem("q", city);
    }
    query.addQueryItem("appid", QString::fromUtf8(OPENWEATHER_API_KEY).trimmed());
    query.addQueryItem("units", "metric");
    query.addQueryItem("lang", "ru");
    url.setQuery(query);

    auto *reply = network.get(QNetworkRequest(url));
    connect(reply, &QNetworkReply::finished, this, [this, reply, city]() {
        handleForecast(reply, city);
    });
}

void MainWindow::handleCurrentWeather(QNetworkReply *reply, const QString &city)
{
    const auto networkError = reply->error();
    const QByteArray body = reply->readAll();
    const QString errorText = reply->errorString();
    reply->deleteLater();

    if (networkError != QNetworkReply::NoError) {
        weatherView->setHtml("<h2>Не удалось получить текущую погоду</h2><p>" +
                             errorText.toHtmlEscaped() + "</p>");
        statusLabel->setText("Ошибка запроса текущей погоды");
        loadButton->setEnabled(true);
        return;
    }

    const QJsonObject data = QJsonDocument::fromJson(body).object();
    if (data.value("cod").toInt() != 200) {
        const QString message = data.value("message").toString("Город не найден");
        weatherView->setHtml("<h2>Не удалось найти город</h2><p>" +
                             message.toHtmlEscaped() + "</p>");
        statusLabel->setText("Проверьте название города и API-ключ");
        loadButton->setEnabled(true);
        return;
    }

    currentWeather = data;
    renderDashboard();
    statusLabel->setText("Текущая погода обновлена");
}

void MainWindow::handleForecast(QNetworkReply *reply, const QString &city)
{
    const auto networkError = reply->error();
    const QByteArray body = reply->readAll();
    const QString errorText = reply->errorString();
    reply->deleteLater();

    loadButton->setEnabled(true);

    if (networkError != QNetworkReply::NoError) {
        statusLabel->setText("Ошибка загрузки прогноза: " + errorText);
        return;
    }

    const QJsonObject data = QJsonDocument::fromJson(body).object();
    if (data.value("cod").toString() != "200" && data.value("cod").toInt() != 200) {
        statusLabel->setText("Не удалось загрузить прогноз: " +
                             data.value("message").toString("нет данных"));
        return;
    }

    forecastItems = data.value("list").toArray();
    forecastCity = city;
    updateForecastDays();
    renderDashboard();
    statusLabel->setText("Прогноз загружен для " + city);
}

void MainWindow::updateForecastDays()
{
    dayCombo->clear();
    QSet<QString> seen;

    for (const QJsonValue &value : forecastItems) {
        const QJsonObject item = value.toObject();
        const qint64 timestamp = item.value("dt").toVariant().toLongLong();
        const QString day = QDateTime::fromSecsSinceEpoch(timestamp).toString("dd.MM.yyyy");
        if (!seen.contains(day)) {
            seen.insert(day);
            dayCombo->addItem(day);
        }
    }

    if (dayCombo->count() > 0)
        updateSelectedDay();
}

void MainWindow::updateSelectedDay()
{
    hourCombo->clear();
    const QString selectedDay = dayCombo->currentText();
    if (selectedDay.isEmpty()) {
        renderDashboard();
        return;
    }

    bool hasForecastForDay = false;
    for (const QJsonValue &value : forecastItems) {
        const QJsonObject item = value.toObject();
        const qint64 timestamp = item.value("dt").toVariant().toLongLong();
        const QDateTime dateTime = QDateTime::fromSecsSinceEpoch(timestamp);
        if (dateTime.toString("dd.MM.yyyy") == selectedDay) {
            hasForecastForDay = true;
            hourCombo->addItem(dateTime.toString("HH:mm"));
        }
    }

    if (!hasForecastForDay) {
        renderDashboard();
        return;
    }

    renderDashboard();
}

void MainWindow::updateSelectedHour()
{
    const QString selectedDay = dayCombo->currentText();
    const QString selectedHour = hourCombo->currentText();
    if (selectedDay.isEmpty() || selectedHour.isEmpty())
        return;

    for (const QJsonValue &value : forecastItems) {
        const QJsonObject item = value.toObject();
        const qint64 timestamp = item.value("dt").toVariant().toLongLong();
        const QDateTime dateTime = QDateTime::fromSecsSinceEpoch(timestamp);
        if (dateTime.toString("dd.MM.yyyy") == selectedDay &&
            dateTime.toString("HH:mm") == selectedHour) {

            renderDashboard();
            return;
        }
    }
}

void MainWindow::renderDashboard()
{
    if (currentWeather.isEmpty())
        return;

    const QJsonObject currentMain = currentWeather.value("main").toObject();
    const QJsonArray currentConditions = currentWeather.value("weather").toArray();
    const QJsonObject condition = currentConditions.isEmpty()
        ? QJsonObject() : currentConditions.first().toObject();
    const int conditionId = condition.value("id").toInt();
    const QString currentDescription = condition.value("description").toString("Погодные условия");
    QString currentIcon = QStringLiteral("☁");
    if (conditionId == 800)
        currentIcon = QStringLiteral("☀");
    else if (conditionId >= 801 && conditionId <= 802)
        currentIcon = QStringLiteral("🌤");
    else if (conditionId >= 200 && conditionId < 600)
        currentIcon = QStringLiteral("☂");

    QMap<QString, QList<QJsonObject>> days;
    for (const QJsonValue &value : forecastItems) {
        const QJsonObject item = value.toObject();
        const qint64 timestamp = item.value("dt").toVariant().toLongLong();
        const QString key = QDateTime::fromSecsSinceEpoch(timestamp).toString("yyyy-MM-dd");
        days[key].append(item);
    }

    QString forecastCards;
    int renderedDays = 0;
    const QLocale russian(QLocale::Russian, QLocale::Russia);
    for (auto it = days.cbegin(); it != days.cend() && renderedDays < 5; ++it, ++renderedDays) {
        double low = 1000.0;
        double high = -1000.0;
        QJsonObject representative = it.value().first();
        for (const QJsonObject &item : it.value()) {
            const double temp = item.value("main").toObject().value("temp").toDouble();
            low = qMin(low, temp);
            high = qMax(high, temp);
            if (QDateTime::fromSecsSinceEpoch(item.value("dt").toVariant().toLongLong()).time().hour() == 12)
                representative = item;
        }

        const QDate date = QDate::fromString(it.key(), "yyyy-MM-dd");
        const QJsonArray conditions = representative.value("weather").toArray();
        const QJsonObject dayCondition = conditions.isEmpty() ? QJsonObject() : conditions.first().toObject();
        const int dayId = dayCondition.value("id").toInt();
        QString icon = QStringLiteral("☁");
        if (dayId == 800)
            icon = QStringLiteral("☀");
        else if (dayId >= 801 && dayId <= 802)
            icon = QStringLiteral("🌤");
        else if (dayId >= 200 && dayId < 600)
            icon = QStringLiteral("☂");

        forecastCards += "<td width='20%' style='padding:4px'>"
                         "<table width='100%' cellspacing='0' cellpadding='8' style='background:#1d314b;border:1px solid #2d4562;border-radius:10px'>"
                         "<tr><td style='color:#9bb2ce;font-size:11px;font-weight:bold'>" +
                         russian.toString(date, "ddd").toUpper().toHtmlEscaped() +
                         "</td></tr><tr><td><span style='font-size:22px;color:#f6c867'>" + icon.toHtmlEscaped() +
                         "</span> &nbsp; <b style='font-size:17px'>" + formatTemperature(high) +
                         "</b></td></tr><tr><td style='color:#a8bbd2;font-size:11px'>" +
                         formatTemperature(low) + " &nbsp; " +
                         dayCondition.value("description").toString().toHtmlEscaped() +
                         "</td></tr></table></td>";
    }

    QString selectedDetails;
    const QString selectedDay = dayCombo->currentText();
    const QString selectedHour = hourCombo->currentText();
    if (!selectedDay.isEmpty() && !selectedHour.isEmpty()) {
        for (const QJsonValue &value : forecastItems) {
            const QJsonObject item = value.toObject();
            const QDateTime dateTime = QDateTime::fromSecsSinceEpoch(item.value("dt").toVariant().toLongLong());
            if (dateTime.toString("dd.MM.yyyy") == selectedDay && dateTime.toString("HH:mm") == selectedHour) {
                const QJsonObject main = item.value("main").toObject();
                const QJsonObject wind = item.value("wind").toObject();
                selectedDetails = "<div style='margin-top:12px;padding:12px;background:#1a2a40;border-radius:10px;color:#dce7f5'>"
                                  "<span style='color:#8eabc9;font-size:11px;font-weight:bold'>ПОДРОБНОСТИ · " +
                                  selectedDay.toHtmlEscaped() + " · " + selectedHour.toHtmlEscaped() +
                                  "</span><br><b style='font-size:22px'>" + formatTemperature(main.value("temp").toDouble()) +
                                  "</b> &nbsp; " + weatherDescription(item).toHtmlEscaped() +
                                  "<br><span style='color:#a8bbd2;font-size:12px'>Ощущается " +
                                  formatTemperature(main.value("feels_like").toDouble()) +
                                  " &nbsp; · &nbsp; Влажность " + QString::number(main.value("humidity").toInt()) +
                                  "% &nbsp; · &nbsp; Ветер " + QString::number(wind.value("speed").toDouble(), 'f', 1) +
                                  " м/с</span></div>";
                break;
            }
        }
    }

    QString html = "<div style='color:#edf3fb;font-family:Segoe UI;padding:4px'>"
                   "<table width='100%' cellspacing='0' cellpadding='0' style='background:#192b43;border:1px solid #365272;border-radius:16px'>"
                   "<tr><td style='padding:20px 24px;width:62%'>"
                   "<div style='color:#8faecc;font-size:11px;font-weight:bold;letter-spacing:1px'>" +
                   currentWeather.value("name").toString(forecastCity).toUpper().toHtmlEscaped() +
                   "</div><div style='font-size:56px;font-weight:bold;color:#f3f6fc;margin-top:8px'>" +
                   formatTemperature(currentMain.value("temp").toDouble()) +
                   "</div><div style='font-size:16px;font-weight:bold;color:#cfdded'>" +
                   currentDescription.toHtmlEscaped() +
                   "</div><table width='100%' cellspacing='0' cellpadding='8' style='margin-top:14px'><tr>"
                   "<td style='background:#213954;border-radius:8px;color:#8fa9c6;font-size:10px'>ОЩУЩАЕТСЯ<br><b style='color:#f3f6fc;font-size:13px'>" +
                   formatTemperature(currentMain.value("feels_like").toDouble()) +
                   "</b></td><td width='8'></td><td style='background:#213954;border-radius:8px;color:#8fa9c6;font-size:10px'>ВЛАЖНОСТЬ<br><b style='color:#f3f6fc;font-size:13px'>" +
                   QString::number(currentMain.value("humidity").toInt()) +
                   "%</b></td><td width='8'></td><td style='background:#213954;border-radius:8px;color:#8fa9c6;font-size:10px'>ВЕТЕР<br><b style='color:#f3f6fc;font-size:13px'>" +
                   QString::number(currentWeather.value("wind").toObject().value("speed").toDouble(), 'f', 1) +
                   " м/с</b></td></tr></table></td>"
                   "<td align='center' style='width:38%;font-size:92px;color:#d5e5f4'><span style='color:#f6c867'>☀</span><br>" +
                   currentIcon.toHtmlEscaped() + "</td></tr></table>"
                   "<div style='margin:18px 2px 8px;color:#8faecc;font-size:12px;font-weight:bold;letter-spacing:1px'>ПРОГНОЗ НА 5 ДНЕЙ</div>";
    if (forecastCards.isEmpty())
        html += "<div style='color:#91a8c4;padding:8px'>Загружаем прогноз…</div>";
    else
        html += "<table width='100%' cellspacing='0' cellpadding='0'><tr>" + forecastCards + "</tr></table>";
    html += selectedDetails + "</div>";
    weatherView->setHtml(html);
}

QString MainWindow::weatherDescription(const QJsonObject &item) const
{
    const QJsonArray weather = item.value("weather").toArray();
    return weather.isEmpty()
        ? QStringLiteral("Описание отсутствует")
        : weather.first().toObject().value("description").toString();
}

QString MainWindow::formatTemperature(double value) const
{
    return QString::number(value, 'f', 1) + " °C";
}
