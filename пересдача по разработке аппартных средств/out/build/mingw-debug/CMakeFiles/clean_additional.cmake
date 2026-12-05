# Additional clean files
cmake_minimum_required(VERSION 3.16)

if("${CONFIG}" STREQUAL "" OR "${CONFIG}" STREQUAL "Debug")
  file(REMOVE_RECURSE
  "CMakeFiles\\WeatherQt_autogen.dir\\AutogenUsed.txt"
  "CMakeFiles\\WeatherQt_autogen.dir\\ParseCache.txt"
  "WeatherQt_autogen"
  )
endif()
