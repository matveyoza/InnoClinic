import { createBrowserRouter, RouterProvider, Navigate } from "react-router-dom";
import { LogInPage } from "./pages/LogInPage/LogInPage";
import { MainPage, mainPageLoader } from "./pages/MainPage/MainPage";
import { ProfilePage } from "./pages/ProfilePage/ProfilePage";
import { SignUpPage } from "./pages/SignUpPage/SignUpPage";
import { ProtectedRoute } from "./components/ProtectedRoute";
import { GlobalError } from "./components/GlobalError";
import { RootLayout } from "./Layouts/RootLayout";

const router = createBrowserRouter([
    {
        element: <RootLayout />,
        errorElement: <GlobalError />,
        children: [
            {
                path: "/login",
                element: <LogInPage />,
            },
            {
                path: "/register",
                element: <SignUpPage />,
            },
            {
                element: <ProtectedRoute />,
                children: [
                    {
                        path: "/main",
                        element: <MainPage />,
                        loader: mainPageLoader,
                    },
                    {
                        element: <ProtectedRoute allowedRoles={["Patient"]} />,
                        children: [
                            {
                                path: "/profile",
                                element: <ProfilePage />,
                            },
                        ],
                    },
                ],
            },
            {
                path: "*",
                element: <Navigate to="/login" replace />,
            },
        ],
    },
]);

export const App = () => {
    return <RouterProvider router={router} />;
};