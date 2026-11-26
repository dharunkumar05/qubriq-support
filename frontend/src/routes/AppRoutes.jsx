import React, { Suspense, lazy } from 'react';
import { Routes, Route, Navigate } from 'react-router-dom';
import ModulePage from '../pages/ModulePage';

const LandingPage = lazy(() => import('../pages/LandingPage'));
const OAuthCallbackPage = lazy(() => import('../pages/OAuthCallbackPage'));
const UsersPage = lazy(() => import('../pages/UsersPage'));
const BookingsPage = lazy(() => import('../pages/BookingsPage'));
const FleetPage = lazy(() => import('../pages/FleetPage'));
const LoadPlanPage = lazy(() => import('../pages/LoadPlanPage'));
const RoutesPage = lazy(() => import('../pages/RoutesPage'));
const EWayBillsPage = lazy(() => import('../pages/EWayBillsPage'));
const TrackingPage = lazy(() => import('../pages/TrackingPage'));
const DeliveryPage = lazy(() => import('../pages/DeliveryPage'));
const PredictionsPage = lazy(() => import('../pages/PredictionsPage'));
const DisruptionsPage = lazy(() => import('../pages/DisruptionsPage'));
const DashboardPage = lazy(() => import('../pages/DashboardPage'));

export const MODULE_DEFINITIONS = [
  {
    key: 'dashboard',
    path: '/dashboard',
    title: 'Dashboard & Analytics',
    roles: ['Admin', 'Dispatcher', 'BookingCustomer', 'ShipmentRecipient'],
    component: DashboardPage,
    description: 'Role-specific operational KPIs and predictions.',
  },
  {
    key: 'bookings',
    path: '/bookings',
    title: 'Shipment Booking',
    roles: ['Admin', 'Dispatcher', 'BookingCustomer'],
    component: BookingsPage,
    description: 'Create, edit, and manage cargo bookings.',
  },
  {
    key: 'fleet',
    path: '/fleet',
    title: 'Fleet & Capacity',
    roles: ['Admin', 'Dispatcher'],
    component: FleetPage,
    description: 'Manage vehicles, drivers, and capacity allocation.',
  },
  {
    key: 'load-plan',
    path: '/load-plan',
    title: '3D Load Optimization',
    roles: ['Admin', 'Dispatcher'],
    component: LoadPlanPage,
    description: 'Priority-based 3D bin-packing and axle weight distribution.',
  },
  {
    key: 'routes',
    path: '/routes',
    title: 'Route Planning',
    roles: ['Admin', 'Dispatcher'],
    component: RoutesPage,
    description: 'Multi-stop deadline-aware route sequencing.',
  },
  {
    key: 'ewaybills',
    path: '/ewaybills',
    title: 'E-Way Bill Compliance',
    roles: ['Admin', 'Dispatcher', 'BookingCustomer'],
    component: EWayBillsPage,
    description: 'Validity monitoring, risk alerts, and extension requests.',
  },
  {
    key: 'tracking',
    path: '/tracking',
    title: 'Real-Time Tracking',
    roles: ['Admin', 'Dispatcher', 'BookingCustomer', 'ShipmentRecipient'],
    component: TrackingPage,
    description: 'Live GPS map, SignalR updates, and shipment timeline.',
  },
  {
    key: 'delivery',
    path: '/delivery',
    title: 'Delivery & Notifications',
    roles: ['Admin', 'Dispatcher', 'BookingCustomer', 'ShipmentRecipient'],
    component: DeliveryPage,
    description: 'In-app notifications and recipient delivery confirmation.',
  },
  {
    key: 'predictions',
    path: '/predictions',
    title: 'AI Predictive Engine',
    roles: ['Admin', 'Dispatcher'],
    component: PredictionsPage,
    description: 'ML.NET delay, breakdown, and exception risk predictions.',
  },
  {
    key: 'disruptions',
    path: '/disruptions',
    title: 'Disruption Analysis',
    roles: ['Admin', 'Dispatcher'],
    component: DisruptionsPage,
    description: 'Graph-based hub/route failure impact and recovery plans.',
  },
  {
    key: 'users',
    path: '/users',
    title: 'User Management',
    roles: ['Admin'],
    component: UsersPage,
    description: 'Manage platform users and role assignments.',
  },
];

export default function AppRoutes({ user, onAuthSuccess, onLogout }) {
  return (
    <Suspense fallback={<div className="main-content">Loading module...</div>}>
      <Routes>
        <Route
          path="/"
          element={
            user ? (
              <Navigate to="/dashboard" replace />
            ) : (
              <LandingPage onAuthSuccess={onAuthSuccess} />
            )
          }
        />
        <Route
          path="/oauth/callback"
          element={
            user ? (
              <Navigate to="/dashboard" replace />
            ) : (
              <OAuthCallbackPage onAuthSuccess={onAuthSuccess} />
            )
          }
        />
        {MODULE_DEFINITIONS.map((mod) => {
          const Component = mod.component;
          return (
            <Route
              key={mod.key}
              path={mod.path}
              element={
                user ? (
                  Component ? (
                    <Component user={user} onLogout={onLogout} />
                  ) : (
                    <ModulePage title={mod.title} description={mod.description} />
                  )
                ) : (
                  <Navigate to="/" replace />
                )
              }
            />
          );
        })}
        <Route path="*" element={<Navigate to={user ? '/dashboard' : '/'} replace />} />
      </Routes>
    </Suspense>
  );
}
