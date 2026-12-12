import { Routes } from '@angular/router';
import { authGuard, guestGuard } from './core/guards/auth.guard';
import { LoginComponent } from './features/auth/login.component';
import { BranchesComponent } from './features/branches/branches.component';
import { CategoriesComponent } from './features/catalog/categories.component';
import { ProductsComponent } from './features/catalog/products.component';
import { UnitsComponent } from './features/catalog/units.component';
import { CustomersComponent } from './features/customers/customers.component';
import { DashboardComponent } from './features/dashboard/dashboard.component';
import { InventoryComponent } from './features/inventory/inventory.component';
import { PurchasesComponent } from './features/inventory/purchases.component';
import { SuppliersComponent } from './features/inventory/suppliers.component';
import { KitchenDisplayComponent } from './features/kitchen/kitchen-display.component';
import { PosTerminalComponent } from './features/pos/pos-terminal.component';
import { ReportsComponent } from './features/reports/reports.component';
import { ReturnsComponent } from './features/returns/returns.component';
import { UsersComponent } from './features/users/users.component';
import { ShellComponent } from './layout/shell.component';

export const routes: Routes = [
  {
    path: 'login',
    component: LoginComponent,
    canActivate: [guestGuard],
  },
  {
    path: '',
    component: ShellComponent,
    canActivate: [authGuard],
    children: [
      { path: 'dashboard', component: DashboardComponent },
      { path: 'pos', component: PosTerminalComponent },
      { path: 'kitchen', component: KitchenDisplayComponent },
      { path: 'products', component: ProductsComponent },
      { path: 'categories', component: CategoriesComponent },
      { path: 'units', component: UnitsComponent },
      { path: 'suppliers', component: SuppliersComponent },
      { path: 'purchases', component: PurchasesComponent },
      { path: 'inventory', component: InventoryComponent },
      { path: 'customers', component: CustomersComponent },
      { path: 'returns', component: ReturnsComponent },
      { path: 'reports', component: ReportsComponent },
      { path: 'users', component: UsersComponent },
      { path: 'branches', component: BranchesComponent },
      { path: '', redirectTo: 'dashboard', pathMatch: 'full' },
    ],
  },
  { path: '**', redirectTo: 'dashboard' },
];
