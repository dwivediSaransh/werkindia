import { ComponentFixture, TestBed } from '@angular/core/testing';
import { BuildAddOnPurchaseUiComponent } from './build-add-on-purchase-ui.component';
import { AddOnService } from './add-on.service';
import { EntitlementService } from './entitlement.service';
import { ActivatedRoute, convertToParamMap } from '@angular/router';

declare const vi: any;

describe('BuildAddOnPurchaseUiComponent', () => {
  let component: BuildAddOnPurchaseUiComponent;
  let fixture: ComponentFixture<BuildAddOnPurchaseUiComponent>;
  let addOnSvcSpy: any;
  let entitlementSvcSpy: any;
  let activatedRouteStub: any;

  const mockAddOns = [
    { id: '1', name: 'Add-on 1', description: 'Description 1', price: 10 },
    { id: '2', name: 'Add-on 2', description: 'Description 2', price: 20 },
  ];

  const mockEntitlements = { unlocks: 5, reveals: 3 };

  beforeEach(async () => {
    addOnSvcSpy = {
      getAvailableAddOns: vi.fn(),
      purchaseAddOn: vi.fn(),
    };
    entitlementSvcSpy = {
      getEntitlements: vi.fn(),
    };
    activatedRouteStub = {
      snapshot: {
        paramMap: convertToParamMap({ orgId: 'org123' }),
      },
    };

    await TestBed.configureTestingModule({
      imports: [BuildAddOnPurchaseUiComponent],
      providers: [
        { provide: AddOnService, useValue: addOnSvcSpy },
        { provide: EntitlementService, useValue: entitlementSvcSpy },
        { provide: ActivatedRoute, useValue: activatedRouteStub },
      ],
    }).compileComponents();

    fixture = TestBed.createComponent(BuildAddOnPurchaseUiComponent);
    component = fixture.componentInstance;
  });

  it('should create', () => {
    expect(component).toBeTruthy();
  });

  it('should load add-ons and entitlements on init', async () => {
    addOnSvcSpy.getAvailableAddOns.mockResolvedValue(mockAddOns);
    entitlementSvcSpy.getEntitlements.mockResolvedValue(mockEntitlements);

    await component.ngOnInit();
    expect(component.vm.addOns).toEqual(mockAddOns);
    expect(component.vm.entitlements).toEqual(mockEntitlements);
    expect(component.vm.loading).toBe(false);
  });

  it('should show loading state initially', async () => {
    addOnSvcSpy.getAvailableAddOns.mockResolvedValue(mockAddOns);
    entitlementSvcSpy.getEntitlements.mockResolvedValue(mockEntitlements);

    fixture.detectChanges(); // triggers ngOnInit
    await fixture.whenStable();
    fixture.detectChanges();

    const compiled = fixture.nativeElement;
    expect(compiled.querySelector('.loading')).toBeTruthy();
  });

  it('should display error when API fails', async () => {
    addOnSvcSpy.getAvailableAddOns.mockRejectedValue({ code: 'API_ERROR' });
    entitlementSvcSpy.getEntitlements.mockResolvedValue(mockEntitlements);

    await component.ngOnInit();
    expect(component.vm.error).toBe('API_ERROR');
    expect(component.vm.loading).toBe(false);
  });

  it('should handle empty add-ons list', async () => {
    addOnSvcSpy.getAvailableAddOns.mockResolvedValue([]);
    entitlementSvcSpy.getEntitlements.mockResolvedValue(mockEntitlements);

    await component.ngOnInit();
    expect(component.vm.addOns.length).toBe(0);
  });

  it('should refresh entitlements after purchase', async () => {
    addOnSvcSpy.getAvailableAddOns.mockResolvedValue(mockAddOns);
    entitlementSvcSpy.getEntitlements.mockResolvedValue(mockEntitlements);
    addOnSvcSpy.purchaseAddOn.mockResolvedValue('http://redirect.test');

    await component.ngOnInit();
    await component.onPurchase('1');

    expect(addOnSvcSpy.purchaseAddOn).toHaveBeenCalledWith('org123', '1');
    expect(entitlementSvcSpy.getEntitlements).toHaveBeenCalledTimes(2); // initial + after purchase
    expect(component.vm.entitlements).toEqual(mockEntitlements);
  });

  it('should show error on purchase failure', async () => {
    addOnSvcSpy.getAvailableAddOns.mockResolvedValue(mockAddOns);
    entitlementSvcSpy.getEntitlements.mockResolvedValue(mockEntitlements);
    addOnSvcSpy.purchaseAddOn.mockRejectedValue({ code: 'PURCHASE_FAILED' });

    await component.ngOnInit();
    await component.onPurchase('1');

    expect(component.vm.error).toBe('PURCHASE_FAILED');
  });
});
