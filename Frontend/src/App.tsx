import { createBrowserRouter, RouterProvider, Navigate } from "react-router-dom";
import { LogInPage } from "./pages/LogInPage/LogInPage";
import { MainPage, mainPageLoader } from "./pages/MainPage/MainPage";
import { ProtectedRoute } from "./components/ProtectedRoute";
import { GlobalError } from "./components/GlobalError";
import { SignUpPage } from "./pages/SignUpPage/SignUpPage";
import { RootLayout } from "./Layouts/RootLayout";
import { ProfilePage } from "./pages/ProfilePage/ProfilePage";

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
                        path: "/profile",
                        element: <ProfilePage />,
                    }
                ]
            },
            {
                path: "*",
                element: <Navigate to="/login" />,
            }
        ]
    }
]);
export const App = () => {
    return <RouterProvider router={router} />; 
};