import { useEffect, useState, type FormEvent } from 'react';
import { useNavigate } from 'react-router-dom';
import axios, { AxiosError } from 'axios';
import toast from 'react-hot-toast';
import { Layout } from '../../Layouts/Layout';
import { FormInput } from '../../components/UI/FormInput';
import { userApi } from '../../api/axios';
import { useUserStore } from '../../store/useUser';
import type { User } from '../../types/user';
import guestAvatar from '../../assets/images/guest.jpg';

interface ProfileFormState {
    userName: string;
    email: string;
    firstName: string;
    lastName: string;
    avatarUrl: string;
}

export const ProfilePage = () => {
    const navigate = useNavigate();
    const user = useUserStore((state) => state.user);
    const setUser = useUserStore((state) => state.setUser);

    const [isEditing, setIsEditing] = useState(false);
    const [isSaving, setIsSaving] = useState(false);
    const [error, setError] = useState<string | null>(null);

    const [formData, setFormData] = useState<ProfileFormState>({
        userName: user?.userName ?? '',
        email: user?.email ?? '',
        firstName: user?.firstName ?? '',
        lastName: user?.lastName ?? '',
        avatarUrl: user?.avatarUrl ?? '',
    });

    useEffect(() => {
        if (user) {
            setFormData({
                userName: user.userName ?? '',
                email: user.email ?? '',
                firstName: user.firstName ?? '',
                lastName: user.lastName ?? '',
                avatarUrl: user.avatarUrl ?? '',
            });
        }
    }, [user]);

    if (!user) {
        return null;
    }

    const displayRoles = Array.isArray(user.roles) ? user.roles.join(', ') : user.roles;

    const handleChange = (field: keyof ProfileFormState, value: string) => {
        setFormData((prev) => ({ ...prev, [field]: value }));
    };

    const handleCancel = () => {
        setFormData({
            userName: user.userName ?? '',
            email: user.email ?? '',
            firstName: user.firstName ?? '',
            lastName: user.lastName ?? '',
            avatarUrl: user.avatarUrl ?? '',
        });
        setError(null);
        setIsEditing(false);
    };

    const handleSubmit = async (e: FormEvent) => {
        e.preventDefault();
        setError(null);

        if (!formData.userName.trim() || !formData.email.trim()) {
            setError('Username and email are required.');
            return;
        }

        setIsSaving(true);
        try {
            const payload = {
                userName: formData.userName.trim(),
                email: formData.email.trim(),
                firstName: formData.firstName.trim() || undefined,
                lastName: formData.lastName.trim() || undefined,
                avatarUrl: formData.avatarUrl.trim() || undefined,
            };

            const response = await userApi.put<User>('/current', payload);

            const updatedUser: User = response.data ? { ...user, ...response.data } : { ...user, ...payload };

            setUser(updatedUser);
            toast.success('Profile updated successfully');
            setIsEditing(false);
        } catch (err: unknown) {
            const axiosError = axios.isAxiosError<{ message?: string }>(err) ? (err as AxiosError<{ message?: string }>) : null;

            const message = axiosError?.response?.data?.message || 'Failed to update profile.';
            setError(message);
            toast.error(message);
        } finally {
            setIsSaving(false);
        }
    };

    const previewAvatar = formData.avatarUrl.trim() || guestAvatar;

    return (
        <Layout user={user}>
            <div className="flex items-center justify-between">
                <h1 className="text-2xl font-bold text-slate-900">My Profile</h1>
                <button
                    type="button"
                    onClick={() => navigate('/main')}
                    className="text-sm font-medium text-emerald-700 hover:text-emerald-800 cursor-pointer"
                >
                    ← Back to Dashboard
                </button>
            </div>

            <div className="mt-4.5 bg-white rounded-xl border border-slate-200 shadow-sm p-6">
                <div className="flex flex-col sm:flex-row sm:items-center sm:justify-between gap-4 pb-6 border-b border-slate-100">
                    <div className="flex items-center gap-4">
                        <img
                            src={previewAvatar}
                            alt={user.userName}
                            onError={(e) => {
                                (e.currentTarget as HTMLImageElement).src = guestAvatar;
                            }}
                            className="w-20 h-20 rounded-full border-2 border-emerald-100 object-cover"
                        />
                        <div>
                            <h2 className="text-lg font-semibold text-slate-900">
                                {user.firstName || user.lastName
                                    ? `${user.firstName ?? ''} ${user.lastName ?? ''}`.trim()
                                    : user.userName}
                            </h2>
                            <p className="text-sm text-slate-500">{user.email}</p>
                            <span className="inline-block mt-1.5 px-2.5 py-0.5 text-xs font-medium bg-emerald-50 text-emerald-700 border border-emerald-200 rounded-full">
                                {displayRoles}
                            </span>
                        </div>
                    </div>

                    {!isEditing && (
                        <button
                            type="button"
                            onClick={() => setIsEditing(true)}
                            className="self-start sm:self-auto px-4 py-2 bg-emerald-600 hover:bg-emerald-700 text-white text-sm font-medium rounded-lg transition-colors cursor-pointer"
                        >
                            Edit Profile
                        </button>
                    )}
                </div>

                {error && (
                    <div className="mt-4 py-3 px-4 text-center text-red-600 bg-red-50 rounded-lg text-sm border border-red-200">
                        {error}
                    </div>
                )}

                <form onSubmit={handleSubmit} className="mt-6 space-y-5">
                    <div className="grid grid-cols-1 md:grid-cols-2 gap-5">
                        <FormInput
                            label="Username"
                            type="text"
                            value={formData.userName}
                            disabled={!isEditing || isSaving}
                            onChange={(e) => handleChange('userName', e.target.value)}
                            required
                        />

                        <FormInput
                            label="Email Address"
                            type="email"
                            value={formData.email}
                            disabled={!isEditing || isSaving}
                            onChange={(e) => handleChange('email', e.target.value)}
                            required
                        />

                        <FormInput
                            label="First Name"
                            type="text"
                            value={formData.firstName}
                            disabled={!isEditing || isSaving}
                            placeholder={isEditing ? 'Enter your first name' : 'Not specified'}
                            onChange={(e) => handleChange('firstName', e.target.value)}
                        />

                        <FormInput
                            label="Last Name"
                            type="text"
                            value={formData.lastName}
                            disabled={!isEditing || isSaving}
                            placeholder={isEditing ? 'Enter your last name' : 'Not specified'}
                            onChange={(e) => handleChange('lastName', e.target.value)}
                        />

                        <FormInput
                            label="Avatar URL"
                            type="url"
                            containerClassName="md:col-span-2"
                            value={formData.avatarUrl}
                            disabled={!isEditing || isSaving}
                            placeholder={
                                isEditing
                                    ? 'https://example.com/avatar.jpg'
                                    : 'Using default avatar'
                            }
                            onChange={(e) => handleChange('avatarUrl', e.target.value)}
                        />
                    </div>

                    {isEditing && (
                        <div className="flex items-center justify-end gap-3 pt-4 border-t border-slate-100">
                            <button
                                type="button"
                                onClick={handleCancel}
                                disabled={isSaving}
                                className="px-4 py-2 rounded-lg border border-slate-200 text-slate-700 hover:bg-slate-50 text-sm font-medium transition-colors cursor-pointer disabled:opacity-50"
                            >
                                Cancel
                            </button>
                            <button
                                type="submit"
                                disabled={isSaving}
                                className="px-5 py-2 rounded-lg bg-emerald-600 hover:bg-emerald-700 text-white text-sm font-medium transition-colors cursor-pointer disabled:opacity-50"
                            >
                                {isSaving ? 'Saving...' : 'Save Changes'}
                            </button>
                        </div>
                    )}
                </form>
            </div>
        </Layout>
    );
};