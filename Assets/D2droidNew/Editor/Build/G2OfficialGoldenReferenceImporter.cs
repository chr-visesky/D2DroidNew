using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Linq.Expressions;
using System.Reflection;
using System.Text;
using UnityEditor;
using UnityEngine;

namespace D2droidNew.Editor.Build
{
    /// <summary>
    /// Headless entry point for acquiring and auditing Unity's official
    /// Fantasy Kingdom sample. The sample is a reference-only dependency and
    /// must never become a production asset dependency.
    /// </summary>
    public static class G2OfficialGoldenReferenceImporter
    {
        private const int ProductId = 298128;
        private const string AcquisitionReportPath = "build/unity-reports/g2-official-reference-acquisition.txt";
        private static object s_ServicesContainer;
        private static object s_UnityConnect;
        private static object s_AssetStoreCache;
        private static object s_DownloadManager;
        private static double s_Deadline;
        private static double s_LoginDeadline;
        private static double s_NextLoginRefresh;
        private static int s_LastProgressBucket = -1;
        private static bool s_Finished;

        public static void AcquireOfficialPackage()
        {
            try
            {
                s_Finished = false;
                s_LastProgressBucket = -1;
                s_Deadline = EditorApplication.timeSinceStartup + 30d * 60d;
                s_LoginDeadline = EditorApplication.timeSinceStartup + 120d;
                s_NextLoginRefresh = 0d;
                EditorApplication.update -= PollLogin;
                EditorApplication.update -= PollAcquisition;

                Type containerType = RequireType("UnityEditor.PackageManager.UI.Internal.ServicesContainer");
                PropertyInfo instanceProperty = containerType.GetProperty(
                    "instance",
                    BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Static | BindingFlags.FlattenHierarchy);
                s_ServicesContainer = instanceProperty?.GetValue(null) ??
                    throw new InvalidOperationException("Unity Package Manager ServicesContainer.instance is unavailable.");

                s_UnityConnect = ResolveService("UnityEditor.PackageManager.UI.Internal.IUnityConnectProxy");
                EditorApplication.update += PollLogin;
                PollLogin();
            }
            catch (Exception exception)
            {
                Finish("ACQUISITION_SETUP_FAILED: " + Unwrap(exception).Message, string.Empty, 2);
            }
        }

        private static void PollLogin()
        {
            if (s_Finished || s_UnityConnect == null)
            {
                return;
            }

            try
            {
                bool userReady = ReadProperty<bool>(s_UnityConnect, "isUserInfoReady");
                bool loggedIn = ReadProperty<bool>(s_UnityConnect, "isUserLoggedIn");
                if (userReady && loggedIn)
                {
                    EditorApplication.update -= PollLogin;
                    Debug.Log("[D2DROID_GOLDEN_REFERENCE] UserInfoReady=True LoggedIn=True");
                    BeginAcquisition();
                    return;
                }

                double now = EditorApplication.timeSinceStartup;
                if (now >= s_NextLoginRefresh)
                {
                    s_NextLoginRefresh = now + 10d;
                    MethodInfo refresh = s_UnityConnect.GetType().GetMethod(
                        "RefreshUserData", BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Instance);
                    refresh?.Invoke(s_UnityConnect, null);
                    Debug.Log($"[D2DROID_GOLDEN_REFERENCE] WaitingForHubSession UserInfoReady={userReady} LoggedIn={loggedIn}");
                }
                if (now >= s_LoginDeadline)
                {
                    Finish("NOT_LOGGED_IN_AFTER_REFRESH", string.Empty, 3);
                }
            }
            catch (Exception exception)
            {
                Finish("LOGIN_REFRESH_FAILED: " + Unwrap(exception).Message, string.Empty, 2);
            }
        }

        private static void BeginAcquisition()
        {
            s_AssetStoreCache = ResolveService("UnityEditor.PackageManager.UI.Internal.IAssetStoreCache");
            object assetStoreClient = ResolveService("UnityEditor.PackageManager.UI.Internal.IAssetStoreClient");
            s_DownloadManager = ResolveService("UnityEditor.PackageManager.UI.Internal.IAssetStoreDownloadManager");
            SubscribeDownloadCallbacks(s_DownloadManager);
            EditorApplication.update -= PollAcquisition;
            EditorApplication.update += PollAcquisition;

            MethodInfo fetch = assetStoreClient.GetType().GetMethod(
                "FetchPurchaseInfos",
                BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Instance);
            if (fetch == null)
            {
                throw new MissingMethodException(assetStoreClient.GetType().FullName, "FetchPurchaseInfos");
            }
            fetch.Invoke(assetStoreClient, new object[] { new long[] { ProductId }, new Action(OnPurchaseInfoFetched) });
            Debug.Log("[D2DROID_GOLDEN_REFERENCE] Purchase entitlement request started.");
        }

        public static void AuditAssetStoreAccess()
        {
            Debug.Log($"[D2DROID_GOLDEN_REFERENCE] ProductId={ProductId}");

            IEnumerable<Type> types = AppDomain.CurrentDomain.GetAssemblies()
                .SelectMany(GetTypesSafely)
                .Where(type =>
                    type.FullName != null &&
                    type.FullName.StartsWith("UnityEditor.PackageManager.UI", StringComparison.Ordinal) &&
                    (type.Name.Contains("AssetStore", StringComparison.OrdinalIgnoreCase) ||
                     type.Name.Contains("OAuth", StringComparison.OrdinalIgnoreCase) ||
                     type.Name.Contains("UnityConnect", StringComparison.OrdinalIgnoreCase)))
                .OrderBy(type => type.FullName)
                .ToArray();

            Debug.Log($"[D2DROID_GOLDEN_REFERENCE] RelevantTypes={types.Count()}");
            foreach (Type type in types)
            {
                Debug.Log("[D2DROID_GOLDEN_REFERENCE_TYPE] " + type.Assembly.GetName().Name + " :: " + type.FullName);
                foreach (MethodInfo method in type.GetMethods(
                             BindingFlags.Public | BindingFlags.NonPublic |
                             BindingFlags.Instance | BindingFlags.Static |
                             BindingFlags.DeclaredOnly))
                {
                    if (method.IsSpecialName)
                    {
                        continue;
                    }
                    string parameters = string.Join(", ", method.GetParameters().Select(parameter =>
                        parameter.ParameterType.Name + " " + parameter.Name));
                    Debug.Log($"[D2DROID_GOLDEN_REFERENCE_METHOD] {type.FullName}.{method.Name}({parameters}) -> {method.ReturnType.Name}");
                }
            }

            DumpServiceShape("UnityEditor.PackageManager.UI.Internal.ServicesContainer");
            DumpServiceShape("UnityEditor.PackageManager.UI.Internal.AssetStoreDownloadManager");
            DumpServiceShape("UnityEditor.PackageManager.UI.Internal.AssetStoreClientV2");
            DumpServiceShape("UnityEditor.PackageManager.UI.Internal.AssetStoreRestAPI");
            DumpServiceShape("UnityEditor.PackageManager.UI.Internal.AssetStoreCache");
            DumpServiceShape("UnityEditor.PackageManager.UI.Internal.UnityConnectProxy");
            DumpServiceShape("UnityEditor.PackageManager.UI.Internal.AssetStoreLocalInfo");
            DumpServiceShape("UnityEditor.PackageManager.UI.Internal.AssetStoreDownloadOperation");
            DumpServiceShape("UnityEditor.PackageManager.UI.Internal.AssetStorePurchaseInfo");
        }

        private static void DumpServiceShape(string fullName)
        {
            Type type = AppDomain.CurrentDomain.GetAssemblies()
                .SelectMany(GetTypesSafely)
                .FirstOrDefault(candidate => candidate.FullName == fullName);
            if (type == null)
            {
                Debug.Log("[D2DROID_GOLDEN_REFERENCE_SHAPE] Missing=" + fullName);
                return;
            }

            foreach (ConstructorInfo constructor in type.GetConstructors(
                         BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Instance))
            {
                Debug.Log("[D2DROID_GOLDEN_REFERENCE_CTOR] " + fullName + "(" +
                          string.Join(", ", constructor.GetParameters().Select(parameter =>
                              parameter.ParameterType.FullName + " " + parameter.Name)) + ")");
            }
            foreach (PropertyInfo property in type.GetProperties(
                         BindingFlags.Public | BindingFlags.NonPublic |
                         BindingFlags.Instance | BindingFlags.Static | BindingFlags.DeclaredOnly))
            {
                Debug.Log($"[D2DROID_GOLDEN_REFERENCE_PROPERTY] {fullName}.{property.Name}:{property.PropertyType.FullName}");
            }
            foreach (FieldInfo field in type.GetFields(
                         BindingFlags.Public | BindingFlags.NonPublic |
                         BindingFlags.Instance | BindingFlags.Static | BindingFlags.DeclaredOnly))
            {
                Debug.Log($"[D2DROID_GOLDEN_REFERENCE_FIELD] {fullName}.{field.Name}:{field.FieldType.FullName}");
            }
            foreach (MethodInfo method in type.GetMethods(
                         BindingFlags.Public | BindingFlags.NonPublic |
                         BindingFlags.Instance | BindingFlags.Static))
            {
                if (method.Name != "Resolve" && method.Name != "ResolveDependencies" &&
                    method.Name != "Get" && method.Name != "OnEnable" &&
                    method.Name != "CreateAndEnableService")
                {
                    continue;
                }
                Debug.Log($"[D2DROID_GOLDEN_REFERENCE_SERVICE_METHOD] {fullName}.{method}");
            }
        }

        private static void OnPurchaseInfoFetched()
        {
            try
            {
                object purchaseInfo = Invoke(
                    s_AssetStoreCache,
                    "GetPurchaseInfo",
                    new object[] { (long?)ProductId });
                if (purchaseInfo == null)
                {
                    Finish("NOT_IN_MY_ASSETS", string.Empty, 4);
                    return;
                }

                Debug.Log("[D2DROID_GOLDEN_REFERENCE] Entitlement=AVAILABLE DisplayName=" +
                          ReadField<string>(purchaseInfo, "displayName"));

                string existingPackage = ReadLocalPackagePath();
                if (!string.IsNullOrEmpty(existingPackage) && File.Exists(existingPackage))
                {
                    Finish("DOWNLOADED", existingPackage, 0);
                    return;
                }

                object result = Invoke(
                    s_DownloadManager,
                    "Download",
                    new object[] { new long[] { (long)ProductId } });
                if (!(result is bool started) || !started)
                {
                    Finish("DOWNLOAD_NOT_STARTED", string.Empty, 5);
                    return;
                }
                Debug.Log("[D2DROID_GOLDEN_REFERENCE] Download=STARTED");
            }
            catch (Exception exception)
            {
                Finish("ENTITLEMENT_OR_DOWNLOAD_FAILED: " + Unwrap(exception).Message, string.Empty, 2);
            }
        }

        private static void SubscribeDownloadCallbacks(object manager)
        {
            AddDelegateField(manager, "onDownloadFinalized", nameof(OnDownloadFinalized));
            AddDelegateField(manager, "onDownloadError", nameof(OnDownloadError));
        }

        private static void AddDelegateField(object target, string fieldName, string callbackName)
        {
            FieldInfo field = target.GetType().GetField(
                fieldName,
                BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Instance);
            if (field == null || !typeof(Delegate).IsAssignableFrom(field.FieldType))
            {
                throw new MissingFieldException(target.GetType().FullName, fieldName);
            }

            MethodInfo invoke = field.FieldType.GetMethod("Invoke");
            ParameterExpression[] parameters = invoke.GetParameters()
                .Select(parameter => Expression.Parameter(parameter.ParameterType, parameter.Name))
                .ToArray();
            MethodInfo callback = typeof(G2OfficialGoldenReferenceImporter).GetMethod(
                callbackName,
                BindingFlags.NonPublic | BindingFlags.Static);
            Expression[] callbackArguments = parameters
                .Select(parameter => (Expression)Expression.Convert(parameter, typeof(object)))
                .ToArray();
            Delegate handler = Expression.Lambda(
                    field.FieldType,
                    Expression.Call(callback, callbackArguments),
                    parameters)
                .Compile();
            field.SetValue(target, Delegate.Combine((Delegate)field.GetValue(target), handler));
        }

        private static void OnDownloadFinalized(object operation)
        {
            if (s_Finished || ReadProperty<long>(operation, "productId") != ProductId)
            {
                return;
            }
            string state = ReadPropertyObject(operation, "state")?.ToString() ?? "Unknown";
            string error = ReadProperty<string>(operation, "errorMessage");
            string path = ReadProperty<string>(operation, "packageNewPath");
            if (string.IsNullOrEmpty(path) || !File.Exists(path))
            {
                path = ReadLocalPackagePath();
            }
            if (!string.IsNullOrEmpty(path) && File.Exists(path))
            {
                Finish("DOWNLOADED", path, 0);
            }
            else
            {
                Finish($"DOWNLOAD_FINALIZED_WITHOUT_PACKAGE State={state} Error={error}", string.Empty, 6);
            }
        }

        private static void OnDownloadError(object operation, object error)
        {
            if (s_Finished || ReadProperty<long>(operation, "productId") != ProductId)
            {
                return;
            }
            Finish("DOWNLOAD_ERROR: " + (error?.ToString() ?? ReadProperty<string>(operation, "errorMessage")),
                string.Empty, 6);
        }

        private static void PollAcquisition()
        {
            if (s_Finished)
            {
                return;
            }
            if (EditorApplication.timeSinceStartup >= s_Deadline)
            {
                Finish("DOWNLOAD_TIMEOUT", string.Empty, 7);
                return;
            }
            if (s_DownloadManager == null)
            {
                return;
            }

            try
            {
                object operation = Invoke(
                    s_DownloadManager,
                    "GetDownloadOperation",
                    new object[] { (long?)ProductId });
                if (operation == null)
                {
                    return;
                }
                int bucket = Mathf.Clamp(
                    Mathf.FloorToInt(ReadProperty<float>(operation, "progressPercentage") * 10f), 0, 10);
                if (bucket != s_LastProgressBucket)
                {
                    s_LastProgressBucket = bucket;
                    Debug.Log($"[D2DROID_GOLDEN_REFERENCE] DownloadProgress={bucket * 10}% State=" +
                              ReadPropertyObject(operation, "state"));
                }
            }
            catch (Exception exception)
            {
                Finish("DOWNLOAD_POLL_FAILED: " + Unwrap(exception).Message, string.Empty, 2);
            }
        }

        private static string ReadLocalPackagePath()
        {
            object localInfo = Invoke(
                s_AssetStoreCache,
                "GetLocalInfo",
                new object[] { (long?)ProductId });
            return localInfo != null ? ReadField<string>(localInfo, "packagePath") : string.Empty;
        }

        private static object ResolveService(string interfaceName)
        {
            Type interfaceType = RequireType(interfaceName);
            MethodInfo resolve = s_ServicesContainer.GetType().GetMethods(
                    BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Instance)
                .First(method => method.Name == "Resolve" && method.IsGenericMethodDefinition &&
                                 method.GetParameters().Length == 0);
            return resolve.MakeGenericMethod(interfaceType).Invoke(s_ServicesContainer, null) ??
                   throw new InvalidOperationException("Unity service could not be resolved: " + interfaceName);
        }

        private static Type RequireType(string fullName)
        {
            return AppDomain.CurrentDomain.GetAssemblies()
                       .SelectMany(GetTypesSafely)
                       .FirstOrDefault(type => type.FullName == fullName) ??
                   throw new TypeLoadException("Unity internal service type is unavailable: " + fullName);
        }

        private static object Invoke(object target, string name, object[] arguments)
        {
            MethodInfo method = target.GetType().GetMethods(
                    BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Instance)
                .First(candidate => candidate.Name == name && candidate.GetParameters().Length == arguments.Length);
            return method.Invoke(target, arguments);
        }

        private static object ReadPropertyObject(object target, string name)
        {
            return target?.GetType().GetProperty(
                name,
                BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Instance)?.GetValue(target);
        }

        private static T ReadProperty<T>(object target, string name)
        {
            object value = ReadPropertyObject(target, name);
            return value is T result ? result : default;
        }

        private static T ReadField<T>(object target, string name)
        {
            object value = target?.GetType().GetField(
                name,
                BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Instance)?.GetValue(target);
            return value is T result ? result : default;
        }

        private static Exception Unwrap(Exception exception)
        {
            while (exception is TargetInvocationException invocation && invocation.InnerException != null)
            {
                exception = invocation.InnerException;
            }
            return exception;
        }

        private static void Finish(string status, string packagePath, int exitCode)
        {
            if (s_Finished)
            {
                return;
            }
            s_Finished = true;
            EditorApplication.update -= PollLogin;
            EditorApplication.update -= PollAcquisition;
            string text = new StringBuilder()
                .AppendLine("Unity official Fantasy Kingdom reference acquisition")
                .AppendLine("ProductId=" + ProductId)
                .AppendLine("Status=" + status)
                .AppendLine("PackagePath=" + packagePath)
                .AppendLine("ProductionDependency=false")
                .AppendLine("ReferenceOnly=true")
                .ToString();
            string absolute = Path.GetFullPath(AcquisitionReportPath);
            Directory.CreateDirectory(Path.GetDirectoryName(absolute) ?? "build/unity-reports");
            File.WriteAllText(absolute, text, new UTF8Encoding(false));
            Debug.Log("[D2DROID_GOLDEN_REFERENCE] " + text.Replace(Environment.NewLine, " "));
            EditorApplication.Exit(exitCode);
        }

        private static IEnumerable<Type> GetTypesSafely(Assembly assembly)
        {
            try
            {
                return assembly.GetTypes();
            }
            catch (ReflectionTypeLoadException exception)
            {
                return exception.Types.Where(type => type != null);
            }
        }
    }
}
