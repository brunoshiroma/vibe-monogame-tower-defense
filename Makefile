DOTNET ?= dotnet
CONFIGURATION ?= Release

DESKTOP_PROJECT := src/TowerDefense.Desktop/TowerDefense.Desktop.csproj
ANDROID_PROJECT := src/TowerDefense.Android/TowerDefense.Android.csproj
ANDROID_SDK_DIR ?= $(if $(ANDROID_HOME),$(ANDROID_HOME),$(HOME)/Android/Sdk)
JAVA_SDK_DIR ?= $(if $(JAVA_HOME),$(JAVA_HOME),$(HOME)/.dotnet/java)
ANDROID_DISPLAY_VERSION ?= 1.0
ANDROID_VERSION ?= 1

.PHONY: all desktop android setup-android run-desktop clean help

all: desktop android

desktop:
	$(DOTNET) build "$(DESKTOP_PROJECT)" --configuration "$(CONFIGURATION)"

android:
	$(DOTNET) build "$(ANDROID_PROJECT)" --configuration "$(CONFIGURATION)" -p:AndroidSdkDirectory="$(ANDROID_SDK_DIR)" -p:JavaSdkDirectory="$(JAVA_SDK_DIR)" -p:ApplicationDisplayVersion="$(ANDROID_DISPLAY_VERSION)" -p:ApplicationVersion="$(ANDROID_VERSION)" -p:GameVersion="$(ANDROID_DISPLAY_VERSION)"

setup-android:
	$(DOTNET) workload install android
	$(DOTNET) build "$(ANDROID_PROJECT)" -t:InstallAndroidDependencies -f net10.0-android -p:AndroidSdkDirectory="$(ANDROID_SDK_DIR)" -p:JavaSdkDirectory="$(JAVA_SDK_DIR)" -p:AcceptAndroidSDKLicenses=True

run-desktop:
	$(DOTNET) run --project "$(DESKTOP_PROJECT)" --configuration "$(CONFIGURATION)"

clean:
	$(DOTNET) clean "$(DESKTOP_PROJECT)" --configuration "$(CONFIGURATION)"
	$(DOTNET) clean "$(ANDROID_PROJECT)" --configuration "$(CONFIGURATION)"

help:
	@echo "make desktop       - compile the desktop game"
	@echo "make android       - compile the Android APK"
	@echo "make all           - compile desktop and Android"
	@echo "make setup-android - install the Android workload, SDK, and Java dependencies"
	@echo "make run-desktop   - compile and run the desktop game"
	@echo "make clean         - clean both projects"
	@echo "Set CONFIGURATION=Debug or Release (default: Release)."
