cmake_minimum_required(VERSION 3.21)
project(WeatherQt VERSION 1.0 LANGUAGES CXX)

set(CMAKE_CXX_STANDARD 17)
set(CMAKE_CXX_STANDARD_REQUIRED ON)
set(CMAKE_AUTOMOC ON)

find_package(Qt6 REQUIRED COMPONENTS Widgets Network)

qt_add_executable(WeatherQt
    main.cpp
    mainwindow.h
    config.h
    mainwindow.cpp
)

target_link_libraries(WeatherQt PRIVATE
    Qt6::Widgets
    Qt6::Network
)

if(WIN32)
    set_target_properties(WeatherQt PROPERTIES WIN32_EXECUTABLE TRUE)
endif()
