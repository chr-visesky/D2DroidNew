cmake_minimum_required(VERSION 3.10)
project(D2droidNew CXX)

option(D2DROID_BUILD_DOMAIN_SMOKE "Build the asset-free domain smoke test" ON)
option(D2DROID_BUILD_FLARE_INTEGRATION "Build the FLARE integration layer" OFF)

# FLARE itself builds as C++98 and with exceptions disabled. Keep the extension
# layer on the same language boundary so Android and desktop use one code path.
set(CMAKE_CXX_STANDARD 98)
set(CMAKE_CXX_STANDARD_REQUIRED ON)
set(CMAKE_CXX_EXTENSIONS OFF)

if(NOT MSVC)
    add_compile_options(-Wall -Wextra -Wshadow -Wconversion -Wno-sign-conversion -fno-exceptions)
endif()

add_library(d2droid_domain STATIC
    engine_ext/src/D2ItemInstanceData.cpp
    engine_ext/src/D2RiftRunState.cpp
    engine_ext/src/D2Services.cpp
)

target_include_directories(d2droid_domain PUBLIC
    ${CMAKE_CURRENT_SOURCE_DIR}/engine_ext/include
)

if(D2DROID_BUILD_DOMAIN_SMOKE)
    enable_testing()
    add_executable(d2droid_domain_smoke tests/smoke/main.cpp)
    target_link_libraries(d2droid_domain_smoke d2droid_domain)
    add_test(NAME d2droid_domain_smoke COMMAND d2droid_domain_smoke)
endif()

if(D2DROID_BUILD_FLARE_INTEGRATION)
    message(FATAL_ERROR
        "FLARE integration is intentionally gated until Delivery Gate G1. "
        "Read docs/authority/DELIVERY_GATES.md before enabling it.")
endif()
